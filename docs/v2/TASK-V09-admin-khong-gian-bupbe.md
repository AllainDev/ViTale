# TASK-V09 — Admin UI: "Không gian búp bê" (thông tin · model 3D · mã QR · in thiệp QR) + thư viện model

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 |
| Phụ thuộc | V08, V06 |
| Effort | H |
| Xử lý | D3, D4, D6 (phía in QR) |

## 1. Mục tiêu (kiểm được)
1. Manager quản lý được trọn vòng: tạo búp bê → gắn/tạo model → upload `.glb` lên R2 có thanh tiến trình → chỉnh tỉ lệ/độ cao xem trước 3D → sinh mã QR theo lô → in thiệp QR A4 → thu hồi mã.
2. Trang `/admin/models` (thư viện model) CRUD đầy đủ, hiển thị model đang gắn búp bê nào.
3. Trang cũ `/admin/characters`, `/admin/tokens` chuyển hướng sang trang mới. Menu: "Búp bê", "Model 3D" thay cho 2 mục cũ.
4. Mã QR in ra là URL `/scan#t=…` (camera điện thoại mở thẳng web).

## 2. Phạm vi file
TẠO
- `frontend/src/lib/adminDolls.ts` (kiểu TS khớp 01-CONTRACTS C.3 + hàm gọi API)
- `frontend/src/app/admin/dolls/page.tsx`, `frontend/src/app/admin/dolls/[id]/page.tsx`, `frontend/src/app/admin/dolls/[id]/print/page.tsx`
- `frontend/src/app/admin/models/page.tsx`
- `frontend/src/components/admin/dolls/DollModelTab.tsx`, `DollTokensTab.tsx`, `ModelUploader.tsx`, `ModelPreview.tsx`, `StatusChip.tsx`, `RevokeDialog.tsx`, `glbCheck.ts`
- `frontend/src/components/admin/dolls/__tests__/glbCheck.test.ts`
SỬA
- `frontend/src/components/admin/adminNav.ts` (thay 2 mục)
- `frontend/src/app/admin/characters/page.tsx` → GHI ĐÈ: `import { redirect } from 'next/navigation'; export default function P() { redirect('/admin/models'); }`
- `frontend/src/app/admin/tokens/page.tsx` → GHI ĐÈ: redirect `/admin/dolls`
- `frontend/src/app/admin/products/page.tsx` — CHỈ thêm: đọc `?edit=<id>` (mở modal sửa sản phẩm đó sau khi danh sách tải) và `?new=doll` (mở modal tạo với `productType: 'Doll'`); bỏ dropdown chọn model trong form sản phẩm NẾU có (gắn model làm ở trang búp bê) — đọc file để xác định; nếu bỏ phức tạp thì giữ, ghi FINDINGS.
- `frontend/src/lib/adminApi.ts` (thêm mã lỗi vào `map` của `adminErrorText`: `DOLL_HAS_NO_MODEL` "Búp bê chưa có model 3D đã upload file — không thể tạo mã QR.", `MODEL_IN_USE` "Model đang gắn với búp bê (hoặc búp bê đã có người sở hữu).", `MODEL_FILE_INVALID` "File không phải model .glb hợp lệ.", `MODEL_FILE_TOO_LARGE` "File vượt quá 50 MB.")
XOÁ (nếu không còn ai import): `frontend/src/components/admin/FileDropzone.tsx`, `frontend/src/hooks/useR2Upload.ts` — CHỈ khi `grep -rn` cho thấy chỉ trang characters cũ dùng; nếu trang products còn dùng thì GIỮ.

## 3. Thiết kế giao diện (admin dùng phong cách hiện có: nền xám nhạt, thẻ trắng `rounded-xl border border-gray-200 shadow-sm`, tiếng Việt)

### 3.1 `/admin/dolls` — danh sách
- Tiêu đề "Búp bê" + nút chính "Tạo búp bê mới" → `/admin/products?new=doll`.
- Lưới thẻ (`grid sm:grid-cols-2 xl:grid-cols-3 gap-4`), mỗi thẻ: ảnh bìa 4:3 (`object-cover`, không có thì khối xám có icon), tên (ưu tiên `nameVi`, dòng nhỏ `name`), slug `font-mono text-xs`.
  Dải chip trạng thái (`StatusChip`):
  - Model: xanh "Model sẵn sàng" (`model.hasFile`) · vàng "Model chưa có file" · đỏ "Chưa gắn model".
  - QR: "Còn trống N" (xám) · "Đã kích hoạt N" (xanh) · "Thu hồi N" (đỏ nhạt).
  - Đã xoá: chip đen "Đã ẩn".
  Cả thẻ là link tới `/admin/dolls/{productId}`.
- Trạng thái rỗng: "Chưa có búp bê nào. Tạo búp bê đầu tiên ở trang Sản phẩm."

### 3.2 `/admin/dolls/[id]` — 3 tab (`role="tablist"`, nhớ tab qua `?tab=info|model|qr`)
**Đầu trang**: ảnh nhỏ + tên + chip như 3.1 + nút "Sửa thông tin & ảnh" → `/admin/products?edit={id}`.
**Tab Thông tin**: bảng chỉ đọc (tên EN/VI, slug, vùng, giá, chiều cao, số ảnh) + cảnh báo nếu thiếu `slug` ("Thiếu slug — trang khách không mở được búp bê này").
**Tab Model 3D** (`DollModelTab`):
- Chưa gắn model: 2 lựa chọn (radio card): (a) "Tạo model mới cho búp bê này" (ô tên, mặc định = tên búp bê) → POST `/admin/models` rồi PUT `/admin/dolls/{id}/model` → hiện `ModelUploader`;
  (b) "Chọn model có sẵn" (select các model `linkedDoll == null`) → PUT link.
- Đã gắn: bố cục 2 cột (≥ lg): trái `ModelPreview` 360×480; phải: tên model, kích thước file (MB, 1 chữ số thập phân), ngày upload, `modelUrl` rút gọn + nút sao chép;
  2 thanh trượt "Tỉ lệ" (0.5–4, bước 0.05) và "Độ cao" (−3–1, bước 0.05) cập nhật preview ngay, nút "Lưu hiển thị" → PUT `/admin/models/{id}` (gửi đủ name/description/regionId hiện tại + 2 giá trị).
  Nút "Thay file .glb" mở `ModelUploader`. Nút phụ "Đổi sang model khác" (select) và "Gỡ model" (confirm; lỗi 409 hiện `adminErrorText`).
**`ModelUploader`** (luồng bắt buộc):
1. `<input type="file" accept=".glb,model/gltf-binary">` + vùng kéo thả.
2. Kiểm phía client bằng `glbCheck.ts`: đuôi `.glb`; `size ≤ 50*1024*1024`; đọc 12 byte đầu (`file.slice(0,12).arrayBuffer()`): 4 byte = `glTF`, uint32 LE byte 4 = 2. Sai ⇒ báo lỗi, không gọi API.
3. `adminFetch('/admin/models/{id}/upload-url', { method:'POST', json:{ fileName: file.name, sizeBytes: file.size } })`.
4. PUT bằng `XMLHttpRequest` (để có `upload.onprogress`): `xhr.open('PUT', uploadUrl); xhr.setRequestHeader('Content-Type', contentType); xhr.send(file)`. Thanh tiến trình %, nút Huỷ (`xhr.abort()`).
   KHÔNG gửi cookie (`withCredentials = false`), KHÔNG thêm header khác.
5. `adminFetch('/admin/models/{id}/confirm-upload', { method:'POST', json:{ key } })` → cập nhật model trong state → preview tải URL mới.
6. Lỗi PUT (status 0/403) ⇒ "Không tải lên được R2. Kiểm tra CORS của bucket (V08 mục 0)."
**`ModelPreview`**: `dynamic(() => import('@/components/AvatarRenderer'), { ssr: false })`, props `modelUrl`, `modelScale`, `modelPositionY`, `lipsSyncEngine={null}`, `animationTag="idle"`.
  Có nút "Thử nói" đổi `animationTag` sang `talking` 3 giây. Khung nền `bg-gradient-to-b from-pink-50 to-amber-50 rounded-xl`.
**Tab Mã QR** (`DollTokensTab`):
- Nếu `!model?.hasFile`: khối vàng "Cần gắn model đã có file trước khi tạo mã QR" + nút sang tab Model; form tạo bị khoá.
- Form "Tạo mã mới": số lượng (1–500, mặc định 10), tên lô (tuỳ chọn, gợi ý "Để trống = tự đặt theo ngày giờ"), nút "Tạo". Thành công ⇒ toast "Đã tạo N mã trong lô {batch}" + lọc bảng theo lô đó + nút "In lô này".
- Thanh lọc: tab trạng thái có số đếm (Tất cả · Còn trống · Đã kích hoạt · Thu hồi · Hết hạn), select lô, ô tìm mã, nút "Xuất CSV" (gọi `adminFetch(..., { raw: true })` → `res.blob()` → tải file), nút "In thiệp QR" → `/admin/dolls/{id}/print?batch=…`.
- Bảng (phân trang 50): QR thu nhỏ (`QRCodeSVG value={t.qrUrl} size={44}`, bấm phóng to modal 240px + nút tải PNG), mã `font-mono text-xs` + sao chép, chip trạng thái, lô, ngày tạo, "Kích hoạt lúc · b***@gmail.com", lý do thu hồi (tooltip).
  Nút "Thu hồi" (chỉ khi `Available` hoặc `Claimed`) → `RevokeDialog`: textarea lý do bắt buộc; nếu `Claimed` thêm cảnh báo đỏ "Người sở hữu sẽ mất búp bê này trong tài khoản". POST revoke.
### 3.3 `/admin/dolls/[id]/print` — thiệp in
- Không sidebar/header khi in: CSS `@media print { aside, header, .no-print { display:none } }` và `@page { size: A4; margin: 10mm; }`.
- Lấy token của lô (`status=available`, pageSize 100, lặp trang tới hết).
- Lưới 3 cột × 4 hàng / trang (`break-inside: avoid`), mỗi ô 60×80 mm viền nét đứt (đường cắt): logo ViTale nhỏ, QR 40 mm (`QRCodeSVG level="M" includeMargin`), dòng "Scan to meet {name}" (EN, `name`),
  dòng "Quét để gặp {nameVi}" (Dancing Script nếu có biến `--font-script`, không thì italic), 6 ký tự cuối của mã `font-mono` cỡ 8pt để đối chiếu.
- Nút "In" (`window.print()`) + ô chọn lô ở trên (class `no-print`). Đếm "N thiệp · M trang".
### 3.4 `/admin/models`
Bảng: tên, mô tả rút gọn, búp bê đang gắn (link), file (✓ + MB / "Chưa có file"), cập nhật lúc, thao tác (Sửa = modal tên/mô tả/vùng; Upload = `ModelUploader` trong modal; Xoá = confirm, 409 hiện lỗi).
Nút "Tạo model" (modal tên/mô tả/vùng — vùng lấy `GET /admin/regions/options`).

### 3.5 `adminNav.ts`
Thay dòng `characters` và `tokens` bằng:
```ts
{ href: '/admin/dolls',  label: 'Búp bê',   icon: 'Sparkles', roles: ['Manager'] },
{ href: '/admin/models', label: 'Model 3D', icon: 'Box',      roles: ['Manager'] },
```
(Nếu sidebar map `icon` string → component, thêm `Sparkles` vào bảng map.)

## 4. `adminDolls.ts`
Khai báo `DollAdminSummary`, `ModelDto`, `TokenDto`, `TokenStatus = 'Available'|'Claimed'|'Revoked'|'Expired'` ĐÚNG tên trường 01-CONTRACTS, và các hàm:
`listDolls()`, `getDoll(id)`, `linkModel(productId, modelId|null)`, `listTokens(productId, {status,batch,search,page,pageSize})`, `generateTokens(productId, count, batchLabel?)`,
`revokeToken(productId, tokenId, reason)`, `exportTokensCsv(productId, batch?)` (trả Blob), `listModels(...)`, `createModel(...)`, `updateModel(...)`, `deleteModel(id)`,
`requestModelUpload(id, fileName, sizeBytes)`, `confirmModelUpload(id, key)`. Tất cả dùng `adminFetch`.

## 5. Test
`glbCheck.test.ts`: file `.gltf` ⇒ lỗi đuôi; 51 MB ⇒ lỗi kích thước (tạo `File` giả với `Object.defineProperty(file, 'size', { value })`); 12 byte `glTF\x02\0\0\0…` ⇒ ok; `glTF` version 1 ⇒ lỗi; `PK..` ⇒ lỗi.

## 6. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| `cd frontend && npx tsc --noEmit && npm run lint && npm test -- glbCheck adminNav && npm run build` | PASS |
| Đăng nhập Manager → Búp bê → Nàng Tấm → tab Model → Thay file → chọn `public/models/nangtam.glb` | thanh % chạy tới 100, preview hiện búp bê, `modelUrl` là domain R2 |
| Kéo thanh Tỉ lệ → Lưu → F5 | giá trị giữ nguyên |
| Tab Mã QR → tạo 12 mã → In lô này | 1 trang A4, 12 thiệp, quét 1 QR bằng điện thoại ⇒ mở `…/scan#t=VID-…` (V11 xử lý trang này) |
| Thu hồi 1 mã → lọc "Thu hồi" | thấy mã + lý do |
| Gắn model cho búp bê thứ 2 đã gắn búp bê 1 | thông báo `MODEL_IN_USE` tiếng Việt |
| `/admin/tokens` | chuyển sang `/admin/dolls` |
| Đăng nhập Admin (kỹ thuật) → `/admin/dolls` | màn "không có quyền" |

## 7. Commit
`feat(admin-web): V09 không gian búp bê (model 3D upload R2 + xem trước, mã QR theo lô, in thiệp), thư viện model`

## 8. Bẫy thường gặp
- `AvatarRenderer` dùng `useLanguage` — trang admin vẫn nằm trong `LanguageProvider` của root layout nên chạy; KHÔNG bọc provider lần nữa.
- Không import `three` ở server component (dùng `dynamic(..., { ssr:false })`).
- `QRCodeSVG` value phải là `qrUrl` (URL), KHÔNG phải `token` thô.
- Trang print phải dùng cùng `AdminShell` (đã đăng nhập) nhưng ẩn khung khi in bằng CSS — không tạo layout riêng.
