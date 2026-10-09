"""Diagnostic: capture stream events separately, parse reconstructed content vs corrected_content."""
import urllib.request, json

data = json.dumps({"message":"Chỉ cho tôi về nón lá truyền thống Việt Nam","language":"vi"}).encode("utf-8")
req = urllib.request.Request("http://host.docker.internal:5000/api/v1/chat/stream",
    data=data,
    headers={"Content-Type":"application/json; charset=utf-8"})
resp = urllib.request.urlopen(req, timeout=120)
buf = b""
content = []
reasoning = []
corrected = None
while True:
    chunk = resp.read(1024)
    if not chunk: break
    buf += chunk
    while b"\n\n" in buf:
        block, buf = buf.split(b"\n\n", 1)
        block = block.decode("utf-8")
        ev = None; dl = None
        for line in block.split("\n"):
            if line.startswith("event: "): ev = line[7:].strip()
            elif line.startswith("data: "): dl = line[6:]
        if not ev or not dl: continue
        try: obj = json.loads(dl)
        except: continue
        if ev == "content" and "delta" in obj:
            content.append(obj["delta"])
        elif ev == "reasoning" and "delta" in obj:
            reasoning.append(obj["delta"])
        elif ev == "corrected_content":
            corrected = obj.get("content", "")

print(f"=== Content deltas: {len(content)}, Reasoning: {len(reasoning)}, Corrected length: {len(corrected) if corrected else 0} ===")
print("=== STREAM (first 700 chars) ===")
print("".join(content)[:700])
print()
if corrected:
    print("=== CORRECTED (first 700 chars) ===")
    print(corrected[:700])
