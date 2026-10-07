# TASK-V3-22 — Kiểm thử tải / DoS (chỉ local + smoke production)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 5 |
| Phụ thuộc | V3-21 |
| Effort | H |
| Skill | `security-review`, `deployment-patterns`, `docker-patterns` |

## ⚠ An toàn
- **Chỉ test hệ thống của chính mình.** Tải nặng (load/spike/soak/abuse) CHỈ chạy ở **local Docker**. Production: chỉ `smoke` ≤ 5 VU ≤ 1 phút, **hỏi chủ dự án trước khi chạy**. Không bao giờ bắn vào URL `*.run.app`.
- Bắn tải vào Cloud Run có thể bật thêm instance ⇒ **tốn tiền**; spam chat ⇒ đốt quota MiniMax ⇒ luôn chạy với `AI_PROVIDER=mock` (tạo provider giả nếu chưa có, chỉ bật khi `ASPNETCORE_ENVIRONMENT=Development`).

## 1. Mục tiêu (kiểm được)
1. Thư mục `loadtest/` (k6) thay `loadtest.js` ở gốc repo: `smoke.js`, `load.js` (0→30 VU, 5 phút), `spike.js` (0→100 VU/10 s — đoàn khách cùng quét QR), `soak.js` (10 VU, 30 phút, theo dõi RAM), `abuse.js` (dò mật khẩu, spam form, spam chat, body 5 MB, giữ kết nối chậm).
2. Ngưỡng: `http_req_failed < 1%`, API đọc `p(95) < 800 ms` (local); khi quá tải trả **429/503 gọn**, không sập, tự hồi phục.
3. `docs/v3/LOADTEST-REPORT.md`: bảng trước/sau (RPS ổn định tối đa/instance, p95, lỗi, RAM đỉnh, điểm nghẽn đầu tiên), đề xuất cấu hình Cloud Run (CPU/RAM/concurrency/max-instances).

## 2. Hiện trạng
`loadtest.js` (k6, 50 VU, `p(95)<200`). Rate limiter có sẵn (`Program.cs`); proxy + secret (V3-04); IP thật (V3-03).

## 3. Phạm vi file
TẠO `loadtest/*.js`, `loadtest/README.md`; XOÁ `loadtest.js`; TẠO provider chat giả (nếu chưa có) + đăng ký có điều kiện trong `Program.cs`; sửa cấu hình giới hạn (Kestrel `MaxRequestBodySize` mặc định 100 KB trừ route upload/import, timeout header/body) nếu test chỉ ra thiếu — mỗi thay đổi ghi lý do + số đo trước/sau.

## 4. Các bước
1. Dựng local giống production: `docker run --cpus=1 --memory=512m` cho backend (hoặc theo cấu hình Cloud Run thật đã ghi ở V3-03), DB = Postgres local hoặc **Neon branch** test, `AI_PROVIDER=mock`.
2. Chạy lần 1 ⇒ ghi số. Sửa những gì gãy (trong phạm vi file). Chạy lần 2 ⇒ ghi số.
3. Production smoke (sau khi chủ dự án đồng ý): `k6 run -e BASE=https://vitale.com.vn loadtest/smoke.js`.

## 5. Kiểm chứng
`LOADTEST-REPORT.md` đủ bảng; build + test PASS; `test ! -e loadtest.js`.

## 6. Commit
`test(load): V3-22 kịch bản k6 local + gia cố theo kết quả`
