# TASK-P07 — "Ask about this doll" → Liên hệ điền sẵn

## File được sửa
- `frontend/src/components/Canvas.tsx` (CHỈ khối form Liên hệ + state `contactForm`)
- `frontend/src/components/dolls/useDollRoute.ts` (hoàn thiện `goToAsk`)
- `frontend/src/lib/locales/en.ts`, `vi.ts` (thêm `contactPage.types.product`)
- Backend CHỈ nếu API gửi liên hệ từ chối giá trị `type = "product"` (xem bước 4).

## Các bước
1. `goToAsk(slug?)`: đặt URL `?screen=contact&topic=product` (+ `&doll=<slug>` nếu có) bằng `pushState`, rồi `setActiveScreen('contact')`.
   Lưu ý CanvasWrapper xoá `doll` khi rời collections → đọc `doll` cho form Liên hệ TRƯỚC khi đổi màn hình, truyền qua
   state/context (vd `sessionStorage` key `vitale:askDoll` bọc try/catch, hoặc state trong Canvas). Chọn cách đơn giản nhất, ghi lý do.
2. Select loại yêu cầu: thêm `<option value="product">` với nhãn EN "About a doll" / VI "Hỏi về búp bê" — đặt LÊN ĐẦU danh sách.
   Không xoá option cũ.
3. Khi vào Liên hệ với `topic=product`: chọn sẵn `product`; nếu có tên búp bê và ô lời nhắn đang rỗng → điền
   `t.dolls.askMessage` (vd "Hi ViTale, I'd like to ask about Nàng Tấm."). Người dùng đã gõ gì thì KHÔNG ghi đè.
   Focus vào ô Họ tên.
4. Kiểm tra endpoint gửi liên hệ (grep `contact` trong backend): nếu có validate danh sách `type` → thêm `product`
   (sửa backend tối thiểu, thêm test). Nếu form hiện chưa gửi lên server → không làm gì thêm, ghi FINDINGS.
5. Test Jest: vào contact với topic=product&doll → select = product, lời nhắn có "Nàng Tấm"; có sẵn lời nhắn → giữ nguyên.
6. E2E mới trong `frontend/e2e/dolls.spec.ts`: mở `/?screen=collections` → bấm "Meet Nàng Tấm" → thấy h1 "Nàng Tấm" →
   bấm "Ask about this doll" → thấy select giá trị `product` và lời nhắn chứa "Nàng Tấm" → Back 2 lần về danh sách.

## Kiểm chứng
`npm run lint && npm run build && npx jest` PASS; `npx playwright test e2e/dolls.spec.ts e2e/showcase.spec.ts` PASS.

## Commit
`feat(dolls): P07 nút hỏi về búp bê dẫn tới form Liên hệ điền sẵn`

## Dừng lại
Báo cáo, chờ xác nhận.
