"""Multi-question stream diagnostic."""
import urllib.request, json, sys, time

def reset_quota():
    try:
        req = urllib.request.Request("http://host.docker.internal:5000/health")
        urllib.request.urlopen(req, timeout=5)
    except Exception:
        pass

def test(question):
    data = json.dumps({"message": question, "language": "vi"}).encode("utf-8")
    req = urllib.request.Request("http://host.docker.internal:5000/api/v1/chat/stream",
        data=data,
        headers={"Content-Type":"application/json; charset=utf-8"})
    buf = b""
    content = []
    reasoning = []
    corrected = None
    try:
        resp = urllib.request.urlopen(req, timeout=120)
        while True:
            ch = resp.read(1024)
            if not ch: break
            buf += ch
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
    except Exception as e:
        print(f"ERR: {e}")
        return None, None, None

    return content, reasoning, corrected

questions = [
    "Kể về áo dài Lemur Cát Tường",
    "Dây đeo eo truyền thống của phụ nữ Hà Nội xưa là gì?",
    "Chùa Một Cột có truyền thuyết gì?",
]

for i, q in enumerate(questions, start=2):
    print(f"\n=== Q{i}: {q} ===")
    content, reasoning, corrected = test(q)
    if content is None:
        print("FAILED")
        continue
    print(f"Content deltas: {len(content)}, Reasoning: {len(reasoning)}, Corrected: {len(corrected or '')}")
    if corrected:
        print(f"Corrected (first 300):")
        print(corrected[:300])
    # Reset quota between tests
    reset_quota()
    time.sleep(2)
