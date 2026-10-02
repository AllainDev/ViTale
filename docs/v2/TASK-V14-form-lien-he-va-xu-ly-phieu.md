# TASK-V14 — Form Liên hệ gửi phiếu thật (theo loại) + trang xử lý phiếu trong admin

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 |
| Phụ thuộc | V13, V06 |
| Effort | H |
| Xử lý | D7, Dolls F2, F3 |

## 1. Mục tiêu (kiểm được)
1. Màn Liên hệ được tách khỏi `Canvas.tsx` thành `components/contact/ContactScreen.tsx`, gửi `POST /requests` thật, trường thay đổi theo loại.
2. Sau khi gửi: màn cảm ơn có mã phiếu `VT-XXXXXX` + kênh sẽ liên hệ. Lỗi: câu đơn giản + tô đỏ đúng ô (`details.field`).
3. Admin `/admin/requests`: Manager thấy 3 loại của mình, Admin chỉ thấy "Hỗ trợ tài khoản"; lọc, tìm, xem chi tiết, nhận phiếu, đổi trạng thái theo luồng, ghi chú, liên hệ nhanh (email/điện thoại/WhatsApp/Zalo).
(Giao diện kính/neumorphism cho màn Liên hệ làm ở V20 — task này dùng class hiện có, tập trung chức năng.)

## 2. Phạm vi file
TẠO
- `frontend/src/components/contact/ContactScreen.tsx`, `contactForm.ts` (kiểu + validate thuần) + `__tests__/contactForm.test.ts`
- `frontend/src/lib/requestsApi.ts`
- `frontend/src/app/admin/requests/page.tsx`, `frontend/src/components/admin/requests/RequestDrawer.tsx`, `requestLabels.ts`
SỬA
- `frontend/src/components/Canvas.tsx` (xoá khối JSX màn contact + state/handler liên quan; render `<ContactScreen … />`)
- `frontend/src/components/contactAutoFill.ts` + test của nó (loại mới)
- `frontend/src/lib/locales/vi.ts`, `en.ts` (`contactPage` mở rộng)
- `frontend/src/components/admin/adminNav.ts` (thêm mục)
- `frontend/src/lib/adminApi.ts` (map lỗi `REQUEST_INVALID_TRANSITION`: "Không thể chuyển sang trạng thái này.")

## 3. Form khách

### 3.1 `contactForm.ts`
```ts
export type RequestType = 'Order' | 'ProductQuestion' | 'AccountSupport' | 'Other';
export type ContactChannel = 'email' | 'phone' | 'whatsapp' | 'zalo';
export interface ContactFormState {
  type: RequestType; name: string; email: string; phone: string; contactChannel: ContactChannel;
  message: string; productSlug: string; quantity: number; deliveryPlace: string; desiredDate: string; accountEmail: string;
  website: string; // honeypot — luôn rỗng, input ẩn
}
export type FieldErrors = Partial<Record<keyof ContactFormState, true>>;
/** Kiểm giống backend (V13 mục 3.2). Trả các ô sai. todayIso = 'YYYY-MM-DD' theo giờ VN. */
export function validateContact(f: ContactFormState, todayIso: string): FieldErrors
/** Body gửi API: chỉ kèm trường thuộc loại đó (Order: productSlug, quantity, deliveryPlace, desiredDate|null; ProductQuestion: productSlug|null; AccountSupport: accountEmail || email). */
export function toRequestBody(f: ContactFormState, language: 'en' | 'vi'): Record<string, unknown>
/** Map ?topic= cũ/mới sang loại: product→ProductQuestion, order→Order, account→AccountSupport, khác→Other. */
export function topicToType(topic: string | null): RequestType | null
```
`todayIso` VN: `new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Ho_Chi_Minh' }).format(new Date())`.

### 3.2 `ContactScreen` — bố cục (giữ cột trái thông tin liên hệ hiện có — chép nguyên khối JSX cột trái từ Canvas)
Cột phải là form:
1. **Chọn loại**: 4 nút dạng chip (`role="radiogroup"`), icon + nhãn: Đặt mua búp bê · Hỏi về sản phẩm · Hỗ trợ tài khoản · Khác/hợp tác.
2. Họ tên*, Email* (điền sẵn từ `useAuth().user` nếu đã đăng nhập).
3. **Cách liên hệ**: radio Email / Điện thoại / WhatsApp / Zalo; chọn khác Email ⇒ hiện ô Số điện thoại* (`type="tel"`, `autoComplete="tel"`).
4. Theo loại:
   - **Order**: chọn búp bê (select từ `fetchDolls()` có sẵn trong `components/dolls/dollsApi.ts`), Số lượng (nút − / + , 1–50), Nơi nhận* (placeholder "Khách sạn / địa chỉ ở Việt Nam"), Ngày muốn nhận (`<input type="date" min={todayIso}>`, tuỳ chọn).
   - **ProductQuestion**: chọn búp bê (tuỳ chọn, có lựa chọn "Câu hỏi chung").
   - **AccountSupport**: Email tài khoản (mặc định = email ở trên).
5. Lời nhắn* (textarea, đếm ký tự 10–4.000).
6. Honeypot: `<input name="website" tabIndex={-1} autoComplete="off" aria-hidden="true" className="absolute -left-[9999px] h-0 w-0 opacity-0">`.
7. Nút gửi (disabled khi đang gửi). Lỗi ô: viền `border-do-son` + dòng nhỏ dưới ô (`aria-describedby`), focus vào ô sai đầu tiên.
Gửi: `requestsApi.create(toRequestBody(form, language))` → màn cảm ơn: con dấu `HeritageStamp` + `format(t.contactPage.thanksTitle, { name })`, mã phiếu lớn `font-mono` + nút sao chép, câu `format(t.contactPage.thanksBody, { channel })`, nút "Gửi yêu cầu khác".
Lỗi API: `userMessage(err, t)`; `err.code === 'VALIDATION_ERROR' && err.details?.field` ⇒ đánh dấu ô tương ứng.
Prefill từ trang búp bê (P07): giữ `applyAskAutoFill` — cập nhật `contactAutoFill.ts` để `type` là `RequestType` (`'product'` cũ ⇒ `'ProductQuestion'`) và điền `productSlug`.

### 3.3 Bản dịch (thêm vào `contactPage`)
`types.order` "Đặt mua búp bê"/"Order a doll" · `types.productQuestion` "Hỏi về sản phẩm"/"Ask about a doll" · `types.accountSupport` "Hỗ trợ tài khoản"/"Account help" · `types.other` "Khác / hợp tác"/"Other / partnership" ·
`channel` "Liên hệ với tôi qua"/"Contact me via" · `phone` "Số điện thoại"/"Phone number" · `chooseDoll` "Chọn búp bê"/"Choose a doll" · `generalQuestion` "Câu hỏi chung"/"General question" ·
`quantity` "Số lượng"/"Quantity" · `deliveryPlace` "Nơi nhận"/"Delivery place" · `deliveryPlaceHint` "Khách sạn hoặc địa chỉ ở Việt Nam"/"Your hotel or an address in Vietnam" ·
`desiredDate` "Ngày muốn nhận (tuỳ chọn)"/"Preferred date (optional)" · `accountEmail` "Email tài khoản"/"Account email" · `messageCount` "{n}/4000" ·
`thanksTitle` "Cảm ơn {name}!"/"Thank you, {name}!" · `thanksBody` "Chúng mình sẽ liên hệ trong 24 giờ qua {channel}."/"We'll get back to you within 24 hours via {channel}." ·
`requestCode` "Mã yêu cầu"/"Request code" · `sendAnother` "Gửi yêu cầu khác"/"Send another request" · `fieldRequired` "Vui lòng điền ô này"/"Please fill in this field" ·
`fieldInvalid` "Thông tin chưa hợp lệ"/"This doesn't look right". Xoá các key loại cũ `general/press/support` nếu không còn dùng.

## 4. Admin `/admin/requests`
### 4.1 `requestLabels.ts`
Nhãn VI cho loại & trạng thái: New "Mới", Contacted "Đã liên hệ", Confirmed "Đã xác nhận", Paid "Đã thanh toán", Delivered "Đã giao", Cancelled "Đã huỷ",
InProgress "Đang xử lý", Answered "Đã trả lời", Resolved "Đã giải quyết", Closed "Đã đóng". Màu chip: New hồng sen đậm; trạng thái kết thúc xám; Cancelled đỏ nhạt; còn lại vàng nhạt.
### 4.2 Trang danh sách
- Manager: tab loại (Đặt hàng · Hỏi sản phẩm · Khác). Admin: tiêu đề "Hỗ trợ tài khoản", không tab.
- Hàng lọc: chip trạng thái kèm số (`counts`), select "Người xử lý: Tất cả / Của tôi / Chưa ai nhận", ô tìm (mã, tên, email; debounce 300 ms).
- Bảng: Mã (font-mono) · Khách (tên + email) · Nội dung tóm tắt (Order: "{qty} × {productName}"; khác: 60 ký tự đầu message — lấy từ detail khi mở, ở list hiển thị productName/—) · Trạng thái · Người xử lý · Tuổi phiếu ("3 giờ", "2 ngày"; > 24 h và còn `New` ⇒ chữ đỏ) · Tạo lúc.
- Bấm dòng ⇒ `RequestDrawer` (panel phải 480 px, mobile full). URL `?id=` để chia sẻ; `?code=` (từ email nội bộ) ⇒ tìm theo code rồi mở.
- Tự làm mới danh sách mỗi 60 s khi tab đang hiển thị (`document.visibilityState`).
### 4.3 `RequestDrawer`
- Đầu: mã + chip trạng thái + loại.
- Khách: tên, email (`mailto:` có sẵn tiêu đề `Re: {code}`), phone (`tel:`), nếu channel whatsapp ⇒ link `https://wa.me/{số chỉ chữ số}`; zalo ⇒ hiện số + nút sao chép. Ngôn ngữ khách (EN/VI) — để nhân viên trả lời đúng tiếng.
- Order: búp bê, số lượng, nơi nhận, ngày muốn nhận. AccountSupport: email tài khoản + (nếu có `accountUserId`) link "Mở hồ sơ người dùng" → `/admin/users/{id}` (V16 tạo trang).
- Lời nhắn (giữ xuống dòng, `whitespace-pre-wrap`, KHÔNG render HTML).
- Hành động: "Nhận phiếu" / "Bỏ nhận"; các nút trạng thái từ `allowedNextStatuses` (Cancelled kiểu nút đỏ có confirm); ô ghi chú kèm khi đổi trạng thái (tuỳ chọn).
- Ghi chú nội bộ: textarea + "Lưu ghi chú".
- Dòng thời gian `events` mới nhất ở trên: icon theo kind, "{staffName} đổi Mới → Đã liên hệ", ghi chú, thời gian tương đối + tooltip tuyệt đối.
### 4.4 Menu
`adminNav.ts` thêm `{ href: '/admin/requests', label: 'Phiếu yêu cầu', icon: 'Inbox', roles: ['Admin', 'Manager'] }` (đặt sau Tổng quan).

## 5. Test
`contactForm.test.ts`: Order thiếu nơi nhận ⇒ lỗi `deliveryPlace`; whatsapp thiếu phone ⇒ lỗi `phone`; message 9 ký tự ⇒ lỗi; ngày quá khứ ⇒ lỗi; `toRequestBody` của ProductQuestion KHÔNG có `quantity`; `topicToType('product')` = `ProductQuestion`.
Cập nhật test `contactAutoFill` cũ theo loại mới (giữ nguyên ý nghĩa các case).
Canvas.test hiện có: cập nhật nếu test truy vấn form contact (chỉ đổi selector, không bỏ assertion).

## 6. Kiểm chứng
| Thao tác | Mong đợi |
|---|---|
| `npx tsc --noEmit && npm run lint && npm test && npm run build` | PASS |
| Khách EN gửi Order 2 búp bê, WhatsApp | màn cảm ơn có mã; email xác nhận tiếng Anh; Manager thấy phiếu ở tab Đặt hàng |
| Manager: Mới → Đã thanh toán | không có nút; chỉ "Đã liên hệ", "Huỷ" |
| Khách VI gửi Hỗ trợ tài khoản | Admin thấy; Manager không thấy |
| Gửi lời nhắn chứa `<b>x</b>` | admin hiển thị nguyên chữ, không in đậm |
| Trang búp bê → "Hỏi về búp bê này" | form chọn sẵn "Hỏi về sản phẩm" + búp bê |

## 7. Commit
`feat(contact): V14 form Liên hệ gửi phiếu theo loại, trang xử lý phiếu trong admin`
