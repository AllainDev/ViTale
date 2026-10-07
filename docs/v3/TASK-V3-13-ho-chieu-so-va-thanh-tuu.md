# TASK-V3-13 — Hộ chiếu số + Thành tựu: làm lại cho to, đẹp, dễ bấm

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 |
| Phụ thuộc | V3-12 |
| Effort | H |
| Xử lý | E2, E6 |
| Skill | `design-system`, `frontend-a11y`, `react-patterns` (+ `frontend-design` nếu có) |

## 1. Mục tiêu (kiểm được)
1. `/{lang}/passport` là **một cuốn sổ hộ chiếu**: desktop 2 trang mở (rộng tối đa 1100 px), mobile 1 trang, vuốt ngang/←→ để lật.
2. Trang: **Bìa** ("HỘ CHIẾU SỐ" hoặc "DIGITAL PASSPORT" theo ngôn ngữ, logo, tên chủ) → **Thông tin** (avatar, tên, ngày cấp = ngày tạo tài khoản, số hộ chiếu = 8 ký tự từ id, búp bê sở hữu) → **Dấu theo miền** (Bắc / Trung / Nam, mỗi tỉnh 1 ô) → **Thị thực** (thành tựu) .
3. Ô tỉnh: chưa có điểm đến ⇒ mờ, không bấm; có điểm đến chưa check-in ⇒ khung nét đứt; đã check-in ⇒ **dấu son đỏ** (`HeritageStamp` có sẵn) nghiêng −8°…8° cố định theo mã tỉnh, có ngày + "2/3 điểm đến". Bấm ô ⇒ mở `DestinationPopup` của V3-12.
4. Vừa check-in xong ⇒ hiệu ứng đóng dấu: dấu rơi `scale(1.6) opacity 0 → scale(1)` 260 ms + rung trang 2 px; giảm chuyển động ⇒ hiện ngay.
5. Thành tựu = **tem thị thực** chữ nhật răng cưa, icon `lucide-react` nét mảnh (KHÔNG emoji, không cúp/huy hiệu gradient), chưa đạt ⇒ tem xám + gợi ý cụ thể cách đạt. Bộ đề xuất: Dấu đầu tiên · Người con miền Bắc/Trung/Nam (đủ dấu 1 miền) · Xuyên Việt (có dấu cả 3 miền) · Gặp Nàng Tấm (lần chat đầu) · Chủ nhân búp bê (mở khoá 1 búp bê) · 34/34.
6. Tiến độ: "12/34 tỉnh · Bắc 5/15 · Trung 4/11 · Nam 3/8" (số tỉnh mỗi miền tính từ dữ liệu, không viết cứng) vẽ như đường chỉ khâu.
7. Khách chưa đăng nhập: bìa + 2 trang mẫu + nút đăng nhập.

## 2. Hiện trạng
- `components/PassportView.tsx` (675 dòng): danh sách điểm + `MapModal` (iframe OpenStreetMap) + `PassportMap` + `CheckpointCard`; gọi `gamification/status`, `all-checkpoints`.
- `components/AchievementsView.tsx` (188 dòng): huy hiệu dùng **emoji** (🌱🧭👑🏛️🎎), điều kiện theo level/số dấu tính ở client.
- `components/CheckinResultModal.tsx`, `components/ui/HeritageStamp.tsx`, `components/passport/PassportMap.tsx`.
- Dữ liệu dấu: `GET /api/v1/gamification/status` (user stamps), check-in V18.

## 3. Phạm vi file
SỬA `components/PassportView.tsx` (tách nhỏ), `components/AchievementsView.tsx`, `components/CheckinResultModal.tsx`, `lib/locales/en.ts`, `vi.ts`.
TẠO `components/passport/PassportBook.tsx`, `PassportPage.tsx`, `StampGrid.tsx`, `VisaStamps.tsx`, `achievements.ts` (quy tắc thuần + test), `usePageFlip.ts`, `e2e/passport-book.spec.ts`.
Backend chỉ sửa nếu `gamification/status` thiếu dữ liệu cần thiết (ngày check-in theo tỉnh, lần chat đầu) — khi đó thêm field, ghi vào `01-CONTRACTS.md` cùng commit.

## 4. Các bước
1. `achievements.ts`: hàm thuần `computeAchievements(status, provinces)` ⇒ `[{ key, unlocked, progress, hintKey }]`. Đồng bộ với dữ liệu server (không tự cộng XP).
2. `PassportBook`: lật trang bằng CSS 3D (`rotateY`, `transform-origin` ở gáy, 500 ms `cubic-bezier(.22,1,.36,1)`); mobile kéo theo tay (pointer events), thả quá 30% ⇒ lật. Nút ←/→ ≥ 44 px, phím mũi tên.
3. `StampGrid` nhóm theo miền (mã tỉnh → miền: bảng trong `achievements.ts`, kiểm với `vnMap34.json`).
4. Bỏ `MapModal` iframe OSM khỏi hộ chiếu (thay bằng mở `DestinationPopup`, tab Vị trí có link chỉ đường).
5. `CheckinResultModal` dùng hiệu ứng đóng dấu mới.

## 5. Test
- `achievements.test.ts`: dữ liệu mẫu ⇒ đúng tem đạt/chưa đạt; tiến độ theo miền.
- e2e: đăng nhập `dev@vitale.vn` (có dấu mẫu nếu seed có) ⇒ thấy dấu đỏ; lật trang bằng phím; 360 px mọi nút ≥ 44 px.
- `grep -rnP "[\x{1F300}-\x{1FAFF}]" frontend/src/components/AchievementsView.tsx frontend/src/components/passport` ⇒ rỗng (không emoji).

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| build + test + e2e passport | PASS |
| `STYLE-CHECKLIST.md` | tick đủ |

## 7. Commit
`feat(passport): V3-13 Hộ chiếu số dạng cuốn sổ, dấu son, tem thị thực`
