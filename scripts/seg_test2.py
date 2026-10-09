import urllib.request, json

data = json.dumps({"text": "## Ý nghĩa văn hóa\n\n- Biểu tượng Việt Nam — nón lá xuất hiện trên quốc kỳ, trong các lễ hội, và là món quà tặng du khách quốc tế."}).encode("utf-8")

req = urllib.request.Request("http://vitale_segmenter:5001/segment",
    data=data,
    headers={"Content-Type": "application/json; charset=utf-8"})
try:
    resp = urllib.request.urlopen(req, timeout=10)
    print("STATUS:", resp.status)
    print("BODY:", resp.read().decode("utf-8"))
except urllib.error.HTTPError as e:
    print("HTTPERR:", e.code, e.read().decode("utf-8"))
