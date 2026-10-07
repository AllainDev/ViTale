# TASK-V3-23 — Kiểm tra tổng đợt 3

| Mục | Giá trị |
|---|---|
| Giai đoạn | cuối |
| Phụ thuộc | tất cả |
| Effort | M |
| Skill | `browser-qa`, `e2e-testing`, `security-review`, `frontend-a11y` |

## 1. Danh sách kiểm (ghi PASS/FAIL + bằng chứng vào `docs/v3/V3-23-REPORT.md`)
1. `scripts/verify.ps1` PASS; so với mốc V3-00: không test nào biến mất.
2. Toàn bộ e2e (`npx playwright test`) PASS.
3. **Hợp đồng QR**: quét 1 mã chưa dùng của Lô 01 trên **môi trường local có dữ liệu lô 01** ⇒ mở đúng Nàng Tấm; URL `/scan#t=` không đổi.
4. Điều hướng E1 đủ bảng; đổi trang không tải lại model; F5 mọi URL không 404.
5. Chat E3: khách 3 câu demo không gọi API; 5 câu/ngày; chủ búp bê không giới hạn; 15 câu injection.
6. Bản đồ + Hộ chiếu: check-in giả lập (Chrome DevTools → Sensors → Location) tại 1 điểm đến ⇒ dấu son xuất hiện, thành tựu "Dấu đầu tiên".
7. Song ngữ: `e2e/i18n.spec.ts` PASS; không trộn EN/VI ngoài trang Khám phá; không còn chữ "AI Passport/Hộ chiếu AI".
8. A11y: Lighthouse mobile ≥ 95 cho `/en/`, `/en/discover`, `/en/dolls`, `/en/passport`, `/en/contact`.
9. Bảo mật: `security-review` trên diff từ commit V3-00 tới HEAD (`git diff <V3-00>..HEAD`); không secret trong bundle (`grep -rn "DevPass123\|sk-\|PROXY_SECRET" frontend/out`).
10. FINDINGS: mọi mục V3-0xx có trạng thái ✅/🗑️ hoặc có task tiếp theo được đề xuất.

## 2. Phạm vi file
TẠO `docs/v3/V3-23-REPORT.md`; sửa nhỏ an toàn (liệt kê). Lỗi lớn ⇒ FINDINGS + hỏi.

## 3. Commit
`docs(v3): V3-23 kiểm tra tổng đợt 3`
