# TASK-V4-28 — Kiểm tra tổng đợt 4

| Mục | Giá trị |
|---|---|
| Giai đoạn | 5 |
| Phụ thuộc | Tất cả task V4 đã ✅ (task đang ⏸️ chờ chủ dự án thì ghi rõ, không chặn) |
| Effort | M |
| Xử lý | Xác nhận lại toàn bộ mục ✅/🟡 của bảng kiểm kê A (`00-KIEM-KE-VA-KE-HOACH.md`) + thanh toán + C1/C2 |
| Skill | `verification-loop`, `browser-qa`, `e2e-testing`, `security-review` |

## 1. Mục tiêu (kiểm được)
Tạo `docs/v4/V4-28-REPORT.md`: mỗi dòng bảng dưới có **lệnh/thao tác đã chạy + kết quả thật** (dán output rút gọn), trạng thái ✅ / ❌ / ⏸️ (chờ chủ dự án). Không sửa code trong task này — lỗi tìm được ⇒ ghi `FINDINGS.md`.

## 2. Danh sách kiểm
| # | Mục | Cách kiểm |
|---|---|---|
| 1 | Toàn bộ test | `scripts/verify.ps1` (build, BE test, tsc, jest) + `npx playwright test` |
| 2 | S1/N2/N3/L3 OAuth | Test tích hợp V4-02 PASS; ghi kết quả thử tay Google/Facebook của chủ dự án (nếu có) |
| 3 | S2/P4 TTS | `curl` POST `/chat/tts` không đăng nhập ⇒ 401; trang khách bấm 3 chip + 2 chấm vàng ⇒ có giọng, Network không có `/chat/tts` (Playwright `page.on('request')`) |
| 4 | S3 traveler | `curl -sI …/api/v1/collections` không `set-cookie`; đếm `travelers` trước/sau 20 request (DB dev) |
| 5 | S4 | Test V4-01 PASS |
| 6 | S5/S6 cookie + HSTS | `curl -sI` + test V4-08 |
| 7 | S7 proxy | `curl https://vitale.com.vn/api/v1/health`; `run.app` ⇒ 403 (nếu đã bật `REQUIRE_PROXY_SECRET`) |
| 8 | S9 email | Test V4-13 PASS |
| 9 | N1 workflow | Lần chạy gần nhất của `health-snapshot` xanh (`gh run list --workflow health-snapshot.yml --limit 3`) |
| 10 | N4/N5 thông báo lỗi | Playwright `/en/login`, `/vi/login`: sai mật khẩu, chưa xác minh, email đã có, mật khẩu yếu ⇒ đúng câu, đúng ngôn ngữ |
| 11 | N6 chấm vàng | `curl …/chat/accessory/nonBaTam?language=vi` ⇒ có `event: content` |
| 12 | C1 | Test V4-04 PASS |
| 13 | C2 | Playwright V4-05 PASS |
| 14 | P1 nén | `curl -H "Accept-Encoding: br" -sI …/collections` ⇒ `content-encoding: br` |
| 15 | P2 tĩnh | Kích thước `nangtam.v2.glb`, nền WebP; header cache 30 ngày |
| 16 | P3 | Test V4-23 PASS |
| 17 | P5 | Trang Sức khoẻ: "Job nền" xanh |
| 18 | L1/L5/L6/L7/L9/L10/L11 | Test V4-24/25/26 PASS; `curl -sI` không còn `x-xss-protection`; `git ls-files` không còn file rác |
| 19 | Riêng tư | Test V4-27 PASS; `/privacy` có mục lưu giữ |
| 20 | Thanh toán | Test V4-14…V4-20 PASS; ghi lại kết quả mua thật/hoàn tiền của V4-22 (nếu đã bật) |
| 21 | Lighthouse | Mobile, 5 trang (`/en`, `/vi/discover`, `/en/dolls`, `/vi/premium`, `/en/contact`): a11y ≥ 95, ghi Performance trước/sau V4-12 |
| 22 | Chi phí | Chủ dự án gửi số liệu: Neon CU-giờ tháng này, GitHub Actions phút, MiniMax ký tự TTS/ngày (so với 0.3 Đợt 0) |

## 3. Phạm vi file
TẠO `docs/v4/V4-28-REPORT.md`; `docs/v4/FINDINGS.md`; `docs/v4/PROGRESS.md`. Không sửa code.

## 4. Các bước
1. Chạy từng dòng mục 2 theo thứ tự, ghi kết quả ngay sau mỗi dòng.
2. Dòng cần production mà agent không có quyền ⇒ ghi lệnh cho chủ dự án chạy, trạng thái ⏸️.
3. Cuối báo cáo: danh sách FINDINGS còn mở, đề xuất việc đợt sau (không tự làm).

## 5. Test / 6. Kiểm chứng
Chính là mục 2.

## 7. Việc chủ dự án làm tay
Chạy các dòng ⏸️, gửi số liệu dòng 22.

## 8. Commit
`docs(v4): V4-28 báo cáo kiểm tra tổng đợt 4`
