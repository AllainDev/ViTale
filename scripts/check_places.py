"""Soát quán ăn trong KB (hanoi_knowledge, category food) với Google Places API (New).

Báo quán đóng cửa vĩnh viễn / tạm đóng / không tìm thấy / lệch toạ độ > 200 m / đổi giờ mở cửa,
và (tuỳ chọn) ghi file SQL cập nhật cột opening_hours. KHÔNG tự sửa DB: đọc báo cáo, soát lại rồi
mới chạy SQL hoặc viết migration tắt quán.

Cần biến môi trường GOOGLE_MAPS_API_KEY (bật "Places API (New)"); key không bao giờ được in ra.
Chạy định kỳ (vd mỗi tháng) — quán Hà Nội đóng / chuyển chỗ khá thường xuyên (Kem Tràng Tiền 9/2026).

    py scripts/check_places.py                  # báo cáo
    py scripts/check_places.py --sql hours.sql  # + SQL cập nhật giờ mở cửa
    py scripts/check_places.py --selftest       # kiểm hàm đổi giờ, không gọi API
"""
import json
import math
import os
import subprocess
import sys
import urllib.request

DAYS = ["Mo", "Tu", "We", "Th", "Fr", "Sa", "Su"]
FIELDS = "places.displayName,places.formattedAddress,places.location,places.businessStatus,places.regularOpeningHours.periods"


def periods_to_spec(periods):
    """regularOpeningHours.periods (day 0 = Chủ nhật) -> "Mo,Tu 06:00-10:00; We off" (định dạng OpeningHours.cs)."""
    if not periods:
        return None
    if len(periods) == 1 and "close" not in periods[0]:
        return "Mo-Su 00:00-24:00"
    by_day = {d: [] for d in DAYS}
    for p in periods:
        o, c = p["open"], p.get("close")
        if c is None:
            return None
        day = DAYS[(o["day"] + 6) % 7]
        by_day[day].append(f'{o["hour"]:02d}:{o["minute"]:02d}-{c["hour"]:02d}:{c["minute"]:02d}')
    groups = {}
    for d in DAYS:
        groups.setdefault(",".join(sorted(by_day[d])) or "off", []).append(d)
    return "; ".join(f'{",".join(days)} {times}' for times, days in groups.items())


def meters(lat1, lon1, lat2, lon2):
    r = math.radians
    a = math.sin(r(lat2 - lat1) / 2) ** 2 + math.cos(r(lat1)) * math.cos(r(lat2)) * math.sin(r(lon2 - lon1) / 2) ** 2
    return 2 * 6371000 * math.asin(math.sqrt(a))


def load_places():
    sql = ("SELECT DISTINCT topic, coalesce(latitude::text,''), coalesce(longitude::text,''), coalesce(opening_hours,'') "
           "FROM hanoi_knowledge WHERE category = 'food' AND is_active AND language = 'vi' ORDER BY topic")
    out = subprocess.run(["docker", "exec", "vitale_db", "psql", "-U", "postgres", "-d", "vitale_db", "-At", "-F", "\t", "-c", sql],
                         capture_output=True, check=True).stdout.decode("utf-8")
    for line in out.splitlines():
        topic, lat, lon, hours = line.split("\t")
        yield topic, float(lat) if lat else None, float(lon) if lon else None, hours or None


def search(key, topic, lat, lon):
    body = {"textQuery": topic.replace(" – ", ", ") + ", Hà Nội", "languageCode": "vi", "maxResultCount": 1}
    if lat is not None:
        body["locationBias"] = {"circle": {"center": {"latitude": lat, "longitude": lon}, "radius": 500.0}}
    req = urllib.request.Request("https://places.googleapis.com/v1/places:searchText", data=json.dumps(body).encode(),
                                 headers={"Content-Type": "application/json", "X-Goog-Api-Key": key, "X-Goog-FieldMask": FIELDS})
    places = json.load(urllib.request.urlopen(req, timeout=30)).get("places", [])
    return places[0] if places else None


def selftest():
    assert periods_to_spec([{"open": {"day": 0, "hour": 0, "minute": 0}}]) == "Mo-Su 00:00-24:00"
    week = [{"open": {"day": d, "hour": 6, "minute": 0}, "close": {"day": d, "hour": 10, "minute": 0}} for d in range(1, 7)]
    assert periods_to_spec(week) == "Mo,Tu,We,Th,Fr,Sa 06:00-10:00; Su off", periods_to_spec(week)
    night = [{"open": {"day": 5, "hour": 18, "minute": 0}, "close": {"day": 6, "hour": 2, "minute": 0}}]
    assert periods_to_spec(night) == "Mo,Tu,We,Th,Sa,Su off; Fr 18:00-02:00", periods_to_spec(night)
    assert round(meters(21.0185, 105.8556, 21.0337, 105.8540)) in range(1600, 1800)
    print("selftest ok")


def main():
    if "--selftest" in sys.argv:
        return selftest()
    key = os.environ.get("GOOGLE_MAPS_API_KEY")
    if not key:
        sys.exit("Thiếu GOOGLE_MAPS_API_KEY (Places API New).")
    sql_path = sys.argv[sys.argv.index("--sql") + 1] if "--sql" in sys.argv else None
    updates, flagged = [], 0
    for topic, lat, lon, hours in load_places():
        p = search(key, topic, lat, lon)
        issues = []
        if p is None:
            issues.append("KHÔNG TÌM THẤY")
        else:
            status = p.get("businessStatus", "OPERATIONAL")
            if status != "OPERATIONAL":
                issues.append(status)  # CLOSED_PERMANENTLY / CLOSED_TEMPORARILY
            loc = p.get("location")
            if lat is not None and loc and meters(lat, lon, loc["latitude"], loc["longitude"]) > 200:
                issues.append(f'LỆCH {meters(lat, lon, loc["latitude"], loc["longitude"]):.0f} m → {p.get("formattedAddress")}')
            spec = periods_to_spec((p.get("regularOpeningHours") or {}).get("periods"))
            if spec and spec != hours:
                issues.append(f"GIỜ: {hours} → {spec}")
                updates.append(f"UPDATE hanoi_knowledge SET opening_hours = '{spec}' WHERE category = 'food' AND topic = '{topic.replace(chr(39), chr(39) * 2)}';")
        if issues:
            flagged += 1
            print(f"{topic}\n    " + "\n    ".join(issues))
    print(f"\n{flagged} quán cần xem lại.")
    if sql_path:
        with open(sql_path, "w", encoding="utf-8") as f:
            f.write("\n".join(updates) + "\n")
        print(f"Đã ghi {len(updates)} câu UPDATE vào {sql_path} (soát trước khi chạy).")


if __name__ == "__main__":
    main()
