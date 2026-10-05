# ViTale v2 — Kế hoạch nâng cấp Admin + giao diện User

> Lập: 2026-10-02 · Người lập: Claude (Cowork) · Người thực thi: Claude Code CLI + MiniMax-M3 trên Windows
> Thư mục: `docs/v2/`. Đây là đợt việc MỚI, tách khỏi `docs/fix-plan/` và `docs/redesign/` (hai đợt đó đã xong / giữ làm lịch sử).

---

## 1. Đọc theo thứ tự (agent BẮT BUỘC)
1. `AGENTS.md` (gốc repo) — luật chung, lệnh Windows, quy ước code. **Luật R1–R10 trong `docs/fix-plan/00-EXECUTION-RULES.md` vẫn áp dụng**, trừ 2 điểm đổi ở mục 4 dưới đây.
2. `docs/v2/00-DECISIONS.md` — mọi quyết định chủ dự án đã chốt. Không tự đổi.
3. `docs/v2/01-CONTRACTS.md` — hợp đồng DB / API / mã lỗi dùng chung giữa backend và frontend. **Backend và frontend phải khớp đúng tên trường, tên mã lỗi ở file này.**
4. File `TASK-Vxx-*.md` đang làm — chỉ làm đúng task đó.

## 2. Vì sao là "hướng dẫn từng bước" chứ không phải "một prompt"
Câu hỏi của chủ dự án: mỗi task nên là 1 prompt hay hướng dẫn chi tiết?
**Trả lời: dùng cả hai, theo tỷ lệ cố định:**
- **Một prompt khởi động DUY NHẤT** (mục 3) — giống nhau cho mọi task, chỉ đổi mã task. Prompt này lo "luật chơi".
- **Mỗi TASK là một file hướng dẫn từng bước**: file nào sửa, hợp đồng nào phải khớp, đoạn code mẫu cho phần dễ sai
  (mật mã, phiên đăng nhập, migration, thuật toán vị trí, bản đồ), test phải viết, lệnh kiểm chứng và kết quả mong đợi.

Lý do: MiniMax làm tốt khi đề bài là checklist cụ thể có tiêu chí PASS/FAIL; khi đề bài là "hãy thiết kế X" nó hay tự
bịa API, đổi tên trường, hoặc làm quá phạm vi. Phần sáng tạo (bố cục giao diện) được viết thành **spec đo được**
(class, token màu, kích thước, trạng thái) thay vì "làm cho đẹp".

## 3. Prompt khởi động (dán vào Claude Code mỗi lần làm 1 task)

```
Bạn là kỹ sư full-stack cẩn thận làm trên repo ViTale (Next.js 16 + .NET 10, Windows, Git Bash).
1. Đọc AGENTS.md, docs/v2/README.md, docs/v2/00-DECISIONS.md, docs/v2/01-CONTRACTS.md.
2. Đọc docs/v2/TASK-VXX-....md và CHỈ làm đúng task đó. Chỉ sửa/tạo/xoá các file ở mục "2. Phạm vi file".
   Thấy lỗi khác → ghi docs/v2/FINDINGS.md (mẫu ở đầu file), KHÔNG tự sửa.
3. Đọc file thật trước khi sửa. Code thật khác mô tả "Hiện trạng" trong task → DỪNG, ghi FINDINGS, hỏi tôi.
4. Tên bảng/cột/endpoint/trường JSON/mã lỗi: dùng ĐÚNG như 01-CONTRACTS.md. Không đổi tên, không thêm trường ngoài hợp đồng.
5. Không thêm package ngoài danh sách trong task. Không nâng version. Không đọc .env.
6. Làm xong: chạy đủ mục "Kiểm chứng" + powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1.
   Lệnh nào FAIL thì sửa tới khi PASS (chỉ trong phạm vi file của task). Không skip test, không nới assertion.
7. Commit 1 lần trên main, author "AllainDev <blablovcl@gmail.com>", message đúng mục "Commit". KHÔNG push.
8. Ghi kết quả vào docs/v2/PROGRESS.md (mẫu ở đầu file). Báo cáo: file đã sửa, kết quả kiểm chứng, việc còn treo.
   Rồi DỪNG chờ tôi xác nhận + đề xuất effort cho task kế tiếp.
Task hôm nay: TASK-VXX
```

## 4. Khác biệt so với luật cũ
- **R4 (branch)**: KHÔNG tạo branch `fix/task-NN`. Commit thẳng trên `main` (chủ dự án đã chọn), 1 task = 1 commit.
- **FINDINGS / PROGRESS**: ghi vào `docs/v2/FINDINGS.md`, `docs/v2/PROGRESS.md` (không ghi vào fix-plan).

## 5. Thứ tự & effort

Ký hiệu effort cho MiniMax: **L** = low, **M** = medium, **H** = high, **X** = rất khó (nên cho Claude làm hoặc chia nhỏ phiên).

| Task | Nội dung | Phụ thuộc | Effort |
|---|---|---|---|
| **Giai đoạn 0 — Nền tảng** ||||
| V00 | Khảo sát, ghi mốc, kiểm R2 (không sửa code) | — | L |
| V01 | Backend: chuẩn lỗi + nhật ký lỗi vào DB + dọn khởi động (F-004, F-037, F-040) | V00 | M |
| V02 | Frontend: thông báo lỗi đơn giản + gửi log lỗi client + trang lỗi/404 (F-039) | V01 | M |
| **Giai đoạn 1 — Bảo mật & phân quyền Admin** ||||
| V03 | Tài khoản nhân viên: role Admin/Manager, khoá, 2FA (DB + domain), seed an toàn (F-038) | V01 | H |
| V04 | Đăng nhập nhân viên: phiên server-side cookie HttpOnly + TOTP 2FA + CSRF + nhật ký (F-017, F-044) | V03 | X |
| V05 | Tách `AdminController` thành controller theo role, áp chính sách quyền | V04 | H |
| V06 | Frontend admin: đăng nhập 2 bước, bảo vệ route, menu theo role, đổi mật khẩu, phiên | V05 | H |
| **Giai đoạn 2 — Búp bê / Model 3D / QR** ||||
| V07 | Backend: liên kết chặt Búp bê ↔ Model 3D ↔ Mã QR + trạng thái mã | V05 | H |
| V08 | Upload model `.glb` thẳng lên Cloudflare R2 (presigned) + xác minh | V07 | H |
| V09 | Admin UI: "Không gian búp bê" (thông tin, ảnh, model 3D, mã QR, in QR) | V08, V06 | H |
| V10 | Backend: API mở khoá búp bê bằng QR, `/me/dolls`, búp bê đang chọn | V07 | M |
| V11 | Frontend: quét QR → trang model 3D, chưa đăng nhập thì đăng nhập xong tự mở khoá | V10, V02 | H |
| V12 | Trợ lý 3D: đổi giữa các búp bê đã sở hữu | V11 | M |
| **Giai đoạn 3 — Kinh doanh & vận hành** ||||
| V13 | Backend: phiếu yêu cầu theo loại (Đặt hàng / Hỏi sản phẩm / Hỗ trợ tài khoản / Khác) | V05 | H |
| V14 | Form Liên hệ gửi phiếu thật + trang xử lý phiếu trong admin | V13, V06 | H |
| V15 | Backend: quản lý người dùng đầy đủ + quản lý nhân viên (F-015) | V05 | H |
| V16 | Frontend: trang quản lý người dùng + nhân viên | V15, V06 | H |
| V17 | Thống kê cho Manager + sức khoẻ hệ thống / nhật ký cho Admin | V13, V15 | M |
| V18 | Thuật toán kiểm tra vị trí Hộ chiếu (backend + lấy GPS phía client) | V01 | H |
| **Giai đoạn 4 — Giao diện người dùng** ||||
| V19 | Design system "kính mờ + nổi khối mềm" (glass + neumorphism) | V02 | M |
| V20 | Tách & làm lại màn Đăng nhập / Hồ sơ / Liên hệ + các trang `/auth/*` | V19, V14 | H |
| V21 | Bản đồ Hộ chiếu mới (34 tỉnh + Hoàng Sa, Trường Sa) + màn Hộ chiếu | V19, V18 | X |
| V22 | Bản đồ trang chủ: đường viền chính xác, nhãn không đè | V21 | M |
| V23 | Các màn còn lại: Búp bê, Trợ lý 3D, header/footer, modal check-in, thành tựu | V19, V12 | H |
| P10 | (có sẵn) `docs/redesign/dolls/TASK-P10-diem-den-song-ngu.md` — tên điểm check-in/chương truyện/voucher song ngữ. Chạy đúng file đó, commit riêng | V21 | H |
| V24 | Song ngữ EN/VI toàn diện + test chặn chữ cứng | P10, V23 | M |
| V25 | Kiểm tra tổng: e2e, bảo mật, a11y, mobile | tất cả | M |

**Đi song song được** (nếu có 2 phiên): nhánh A = V03→V06; nhánh B = V18 (chỉ cần V01). Sau V06: nhánh C = V07→V12, nhánh D = V13→V17.
Giai đoạn 4 làm sau cùng vì đụng nhiều vào `Canvas.tsx`.

⚠️ Khoảng "gãy" có chủ đích (chưa production nên chấp nhận): sau **V04** trang admin cũ không gọi được API cho tới **V06**; sau **V07** trang `/admin/characters`, `/admin/tokens` lỗi cho tới **V09**. Làm liền mạch các cặp này, đừng dừng dài giữa chừng.

Task effort **X** (V04, V21): chia 2 phiên như ghi trong task, mỗi phiên kết thúc bằng build xanh (chưa commit), phiên 2 mới commit.

## 6. Các file trong thư mục
| File | Vai trò |
|---|---|
| `00-DECISIONS.md` | Quyết định đã chốt (role, 2FA, loại phiếu, phong cách, QR, log…) |
| `01-CONTRACTS.md` | Hợp đồng DB, API, mã lỗi, khoá localStorage |
| `02-FINDINGS-DA-DOC.md` | Tổng hợp mọi issue trong `fix-plan/FINDINGS.md` + `redesign/dolls/FINDINGS.md` và task nào xử lý |
| `TASK-V00…V25` | Hướng dẫn từng task |
| `FINDINGS.md` / `PROGRESS.md` | Agent ghi trong lúc làm |

## 7. Việc chủ dự án phải tự làm (agent không làm được)
| Khi | Việc |
|---|---|
| Trước V04 | Sinh `STAFF_SECRET_KEY` (32 byte base64) — lệnh ở V04 mục 0. Đặt vào `backend/WebApi/.env` và server. |
| Trước V03 chạy trên server | Đặt `ADMIN_BOOTSTRAP_USERNAME`, `ADMIN_BOOTSTRAP_PASSWORD` (≥ 12 ký tự). |
| Trước V08 | Cloudflare R2: bật CORS cho bucket, kiểm lifecycle rule (xem V00 mục 3 và V08 mục 0). |
| Sau V08 | Đăng nhập Manager, upload `nangtam.glb` cho búp bê Nàng Tấm qua trang admin. |
| Sau V04 | Cài Google Authenticator / 1Password / Authy để quét mã 2FA. Cất 10 mã khôi phục ở nơi an toàn. |

## 8. Đợt bổ sung (2026-10-02, lần 2) — chạy SAU V25, KHÔNG sửa task cũ
Đọc thêm `03-BO-SUNG.md` (quyết định D14–D16 + hợp đồng mới; chỗ nào khác `00`/`01` thì `03` thắng vì chạy sau).

| Task | Nội dung | Phụ thuộc | Effort |
|---|---|---|---|
| V26 | Dùng thử Trợ lý 3D không cần đăng nhập: 2 câu / IP, hết lượt phải quét QR; chặn ở server | V25 | H |
| V27 | Backend quản lý QR chặt chẽ: lô, lịch sử từng mã, CRUD + hàng loạt, tải ZIP, chống dò mã | V26 | X |
| V28 | Admin UI trang "Mã QR" toàn cục + dùng lại trong không gian búp bê | V27 | H |
| V29 | Phân trang thống nhất mọi danh sách admin | V28 | M |
| V30 | Rà soát: hoàn thiện phần rút gọn của V15–V17, chạy & sửa e2e V25, sửa form Đặt hàng (làm bởi Claude, ghi ở PROGRESS) | V29 | — |
| V31 | Chuẩn bị deploy: static export cho Cloudflare Pages, chuẩn hoá API URL, demo chỉ seed ở dev + checklist hạ tầng (Cloud Run + Neon + R2) | V30 | M |

Các task này được phép sửa CODE mà V00–V25 đã tạo (đó là mục đích của hàng đợi), nhưng KHÔNG sửa các file `TASK-V00…V25.md`.

