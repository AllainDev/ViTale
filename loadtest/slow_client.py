"""V3-22: mạng chậm (kiểu slowloris) — mở N kết nối, gửi header nhỏ giọt. Chỉ chạy vào API LOCAL.

    python loadtest/slow_client.py 127.0.0.1 5099 200

Kỳ vọng: Kestrel cắt kết nối chậm (KeepAliveTimeout / RequestHeadersTimeout) và /health vẫn trả 200 trong lúc bị kéo.
"""
import socket, sys, time, urllib.request

host, port, n = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]) if len(sys.argv) > 3 else 200
assert host in ("127.0.0.1", "localhost"), "chỉ local"

socks = []
for _ in range(n):
    s = socket.create_connection((host, port), timeout=5)
    s.send(b"GET /health HTTP/1.1\r\nHost: x\r\n")
    socks.append(s)

start = time.time()
for rnd in range(9):  # ~45 s
    time.sleep(5)
    alive = []
    for s in socks:
        try:
            s.send(b"X-a: b\r\n")
            alive.append(s)
        except OSError:
            pass
    socks = alive
    t = time.time()
    code = urllib.request.urlopen(f"http://{host}:{port}/health", timeout=10).status
    print(f"{int(t - start):>3}s  kết nối chậm còn sống: {len(socks):>4}/{n}  /health={code} ({(time.time() - t) * 1000:.0f} ms)")
