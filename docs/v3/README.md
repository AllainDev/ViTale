# ViTale v3 — Kế hoạch đợt 3 (2026-10)

> Lập: 2026-10-07 · Người lập: Claude (Cowork) · Người thực thi: Claude Code CLI + MiniMax-M3 trên Windows
> Thư mục: `docs/v3/`. Đợt việc MỚI, chạy sau `docs/v2/` (V00–V31 đã ✅). Site đang **chạy thật** ở `vitale.com.vn`.

---

## 1. Đọc theo thứ tự (agent BẮT BUỘC)
1. `AGENTS.md` (gốc repo) — luật chung, lệnh Windows/Git Bash, quy ước code. Luật R1–R10 (`docs/fix-plan/00-EXECUTION-RULES.md`) vẫn áp dụng, trừ các điểm ở mục 4.
2. `docs/v2/00-DECISIONS.md` + `docs/v2/03-BO-SUNG.md` — quyết định cũ vẫn còn hiệu lực.
3. `docs/v3/00-DECISIONS.md` — quyết định đợt 3. **Chỗ nào khác v2 thì v3 thắng.**
4. `docs/v3/01-CONTRACTS.md` — hợp đồng API/DB/mã lỗi/biến môi trường mới. Tên trường, mã lỗi phải dùng ĐÚNG như file này.
5. File `TASK-V3-xx-*.md` đang làm — chỉ làm đúng task đó.

## 2. Cách chạy
**Cách khuyên dùng:** trong Claude Code gõ `/task V3-01` (hoặc `/task V3-06 chỉ làm phiên 1`, `/task-auto V3-16`, hay một yêu cầu tự do). Lệnh này làm theo `docs/QUY-TRINH.md`: đồng bộ git + đánh giá commit mới → hỏi khi không rõ → làm → kiểm chứng → **tự commit** → ghi `docs/LESSONS.md` nếu tự làm sai. **Lời dặn của bạn luôn thắng các quy định trong plan này.**

Nếu `/task` chưa được cập nhật, dán prompt dưới đây:

```
Bạn là kỹ sư full-stack cẩn thận làm trên repo ViTale (Next.js 16 static export + .NET 10, Windows, Git Bash).
Site đang chạy thật ở vitale.com.vn — không được làm hỏng: link QR đã in (https://vitale.com.vn/scan#t=...),
DOLL_TOKEN_HMAC_SECRET, đăng nhập nhân viên 2FA.
1. Đọc AGENTS.md, docs/v3/README.md, docs/v3/00-DECISIONS.md, docs/v3/01-CONTRACTS.md
   (cần lịch sử thì đọc docs/v2/00-DECISIONS.md, docs/v2/03-BO-SUNG.md).
2. Đọc docs/v3/TASK-V3-XX-....md và CHỈ làm đúng task đó. Chỉ sửa/tạo/xoá file ở mục "3. Phạm vi file".
   Thấy lỗi khác → ghi docs/v3/FINDINGS.md (mẫu ở đầu file), KHÔNG tự sửa.
3. Đọc file thật trước khi sửa. Code thật khác mục "2. Hiện trạng" → DỪNG, ghi FINDINGS, hỏi tôi.
4. Task có "Bước 0 — báo cáo" → làm bước 0, gửi báo cáo rồi DỪNG chờ tôi duyệt mới code tiếp.
5. Không thêm package ngoài danh sách trong task. Không nâng version. Không đọc .env.
6. Làm xong: chạy đủ mục "Kiểm chứng" + powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1.
   FAIL thì sửa tới khi PASS (chỉ trong phạm vi file). Không skip test, không nới assertion.
7. Commit trên main, author "AllainDev <blablovcl@gmail.com>", message đúng mục "Commit". KHÔNG push.
8. Ghi docs/v3/PROGRESS.md (mẫu ở đầu file). Báo cáo: file đã sửa, kết quả kiểm chứng, việc chủ dự án phải làm tay,
   rồi DỪNG chờ tôi xác nhận + đề xuất effort cho task kế tiếp.
Trước khi làm: đọc docs/QUY-TRINH.md và docs/LESSONS.md, làm theo đúng quy trình đó (đồng bộ git, tự commit khi PASS, ghi bài học).
Lời dặn của tôi luôn thắng các quy định trong plan.
Task hôm nay: TASK-V3-XX
```

## 3. Vì sao viết như vậy
MiniMax làm tốt khi đề bài là checklist có tiêu chí PASS/FAIL, làm dở khi đề bài là "hãy thiết kế cho đẹp".
Vì vậy mỗi task ghi rõ: hiện trạng ĐÃ XÁC MINH trong repo (đường dẫn file thật), phạm vi file, việc cần làm,
test, lệnh kiểm chứng. Phần giao diện được viết thành spec đo được (token, kích thước, trạng thái, thời gian animation).

## 4. Khác biệt so với luật cũ
- **Mọi điều trong plan này chỉ là mặc định** — chủ dự án dặn khác thì làm theo chủ dự án (`docs/QUY-TRINH.md`).
- Commit thẳng trên `main`, không tạo branch (như v2). Task lớn được phép 2–3 commit, ghi đủ hash vào PROGRESS.
- FINDINGS/PROGRESS ghi vào `docs/v3/`.
- Task giao diện (V3-07, V3-12 → V3-16) ĐƯỢC đổi thiết kế; được dùng skill `frontend-design` nếu máy có.
- Mọi thao tác trên dashboard Cloudflare / Google Cloud / Neon: agent **chỉ viết hướng dẫn từng bước** vào báo cáo, chủ dự án tự bấm.
- Production: agent **không** chạy lệnh ghi vào DB production, không deploy. Chủ dự án tự làm theo hướng dẫn trong task.

## 5. Thứ tự & effort
Ký hiệu: **L** low · **M** medium · **H** high · **X** rất khó (chia 2 phiên, phiên 1 kết thúc bằng build xanh chưa commit).

| Task | Nội dung | Phụ thuộc | Effort |
|---|---|---|---|
| **Giai đoạn 0 — Gấp (hàng đã bán ra)** ||||
| V3-00 | Khảo sát + ghi mốc + kiểm 3 lỗi nghiêm trọng (không sửa code) | — | L |
| V3-01 | Công cụ **nhập mã QR đã in** + nhập Lô 01 (50 mã Nàng Tấm) | V3-00 | H |
| V3-02 | Sửa trang Mã QR admin (lỗi tab Lô mã, xuất ZIP, nhãn, cột Chủ, gộp 2 nơi quản lý) | V3-01 | M |
| V3-03 | Chặn chi phí + gia cố backend (IP thật sau proxy, lộ lỗi SSE, /health, ?dev=1) | V3-00 | M |
| V3-04 | Đưa API ra sau Cloudflare: proxy `vitale.com.vn/api/v1/*` bằng Pages Functions | V3-03 | H |
| V3-05 | Dọn model 3D: bỏ `avatar.glb`, Nàng Tấm (Quan họ) lên R2 | V3-02 | M |
| **Giai đoạn 1 — Điều hướng & chat** ||||
| V3-06 | Route thật `/en` `/vi`, domain → thẳng 3D, đăng xuất → Khám phá, giữ `/scan` | V3-04 | X |
| V3-07 | Header chuẩn, responsive, EN/VI không vỡ, đổi tên "Hộ chiếu số" | V3-06 | M |
| V3-08 | Chat: 3 câu demo cho khách, khoá + giữ câu hỏi qua đăng nhập, 5 câu/ngày, giới hạn token, chống prompt injection, chữ hiện mượt | V3-06 | H |
| V3-09 | Rà soát tính năng ẩn danh/khách cũ (D14, mã chờ, ?dev=1) | V3-08 | M |
| **Giai đoạn 2 — Điểm đến, bản đồ, hộ chiếu** ||||
| V3-10 | Backend: điểm đến (câu chuyện, ảnh, loại, bán kính tới 5 km) + API công khai theo tỉnh | V3-00 | H |
| V3-11 | Soạn nội dung điểm đến EN/VI + ảnh có giấy phép (chạy song song được) | V3-10 | H |
| V3-12 | Bản đồ "09 — Destinations": bỏ danh sách, map to, giữ vẽ nét, popup Ảnh/GPS/Câu chuyện | V3-10 | X |
| V3-13 | Hộ chiếu số + Thành tựu: làm lại (cuốn sổ, dấu son, tem thị thực) | V3-12 | H |
| **Giai đoạn 3 — Giao diện còn lại** ||||
| V3-14 | Animation hướng dẫn mở khoá búp bê (dưới búp bê) | V3-07 | M |
| V3-15 | Đồng bộ UI: Búp bê, Hồ sơ, màn chờ, màn khoá — "bớt AI" | V3-14 | H |
| V3-16 | Liên hệ: Facebook/TikTok, rà form | V3-07 | L |
| V3-17 | SEO kỹ thuật (metadata từng trang, hreflang, sitemap, JSON-LD) | V3-06, V3-12, V3-15 | M |
| **Giai đoạn 4 — Admin kinh doanh** ||||
| V3-18 | Khu vực / điểm check-in: thứ tự, kiểm GPS, bán kính, xem trước | V3-10 | M |
| V3-19 | Thống kê có tác dụng (phễu, lô QR, phiếu quá hạn, chi phí chat) | V3-08, V3-13 | H |
| **Giai đoạn 5 — Admin kỹ thuật & kiểm thử** ||||
| V3-20 | Test phiếu yêu cầu end-to-end | V3-16 | M |
| V3-21 | Sức khoẻ hệ thống chi tiết (Cloud Run, Neon, R2, MiniMax, proxy) | V3-04 | H |
| V3-22 | Kiểm thử tải / DoS (chỉ local + smoke production) | V3-21 | H |
| V3-23 | Kiểm tra tổng | tất cả | M |

**Chạy thật theo thứ tự:** 00 → 01 → 02 → 03 → 04 → 05 → 06 → …
**Song song được** (nếu có 2 phiên): V3-10 → V3-11 chạy cùng lúc với V3-06 → V3-09.

## 6. Skill nên dùng (đã có sẵn trong `.claude/skills/` của repo)
| Task | Skill |
|---|---|
| Mọi task | `verification-loop`, plugin `karpathy-skills` (thay đổi tối thiểu) |
| V3-01, V3-02 | `api-design`, `csharp-testing`, `security-review` |
| V3-03, V3-04, V3-22 | `security-review`, `deployment-patterns`, `error-handling` |
| V3-05 | `deployment-patterns` |
| V3-06, V3-17 | `nextjs-turbopack`, `frontend-patterns`, `e2e-testing` |
| V3-07, V3-12 → V3-16 | `design-system`, `frontend-a11y`, `react-patterns`, `react-performance` (+ `frontend-design` nếu máy có) |
| V3-08 | `security-review`, `backend-patterns`, `react-testing` |
| V3-10, V3-18 | `database-migrations`, `postgres-patterns`, `contract-first` |
| V3-19, V3-21 | `backend-patterns`, `postgres-patterns` |
| V3-20, V3-23 | `e2e-testing`, `browser-qa` |
Không có skill đó trên máy → bỏ qua, làm bình thường, KHÔNG dừng.

## 7. Các file trong thư mục
| File | Vai trò |
|---|---|
| `00-DECISIONS.md` | Quyết định đợt 3 (E1–E14) |
| `01-CONTRACTS.md` | API / DB / mã lỗi / biến môi trường mới |
| `QUESTIONS.md` | Câu hỏi đã trả lời + còn mở |
| `STYLE-CHECKLIST.md` | Checklist "bớt AI" cho mọi task giao diện |
| `TASK-V3-00…23` | Hướng dẫn từng task |
| `FINDINGS.md` / `PROGRESS.md` | Agent ghi trong lúc làm (FINDINGS đã có 13 mục từ khảo sát 07/10) |

## 8. Việc chủ dự án phải tự làm
| Khi | Việc |
|---|---|
| Sau V3-00 | Đọc báo cáo 3 lỗi nghiêm trọng (FINDINGS V3-001…003), làm theo hướng dẫn kiểm tra trên Cloud Run |
| Sau V3-01 (deploy xong) | Đăng nhập Manager trên `vitale.com.vn/admin`, nhập file `Claude outputs/qr-lo-01-nang-tam/noi-bo/danh-sach-ma.csv`, quét thử mã KIỂM THỬ |
| V3-03 | Đặt `max-instances`, `TRUSTED_PROXIES`/proxy secret trên Cloud Run theo lệnh task ghi sẵn |
| V3-04 | Cloudflare Pages: thêm biến `API_ORIGIN`, `PROXY_SECRET`; Cloudflare: 1 luật rate limit cho `/api/v1/auth/*` |
| Sau V3-05 | Đăng nhập Manager, upload `nangtam.glb` cho búp bê Nàng Tấm |
| V3-11 | Duyệt giọng văn 5 điểm đến mẫu |
| V3-21 | Cấp quyền `roles/monitoring.viewer` cho service account Cloud Run; thêm GitHub Secret cho cron |
