import urllib.request, json
data = json.dumps({"text": "Hồ Gươm là hồ nước lớn giữa Hà Nội"}).encode("utf-8")
req = urllib.request.Request("http://localhost:5001/segment", data=data, headers={"Content-Type":"application/json"})
try:
    resp = urllib.request.urlopen(req, timeout=10)
    print("STATUS:", resp.status)
    print("BODY:", resp.read().decode("utf-8"))
except urllib.error.HTTPError as e:
    print("HTTP ERR:", e.code, e.read().decode("utf-8"))
except Exception as e:
    print("ERR:", e)
