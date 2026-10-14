# TASK-V4-05 — Câu hỏi gõ khi chưa đăng nhập: thẻ "Hỏi Nàng Tấm" 1 chạm, giữ 24 giờ

| Mục | Giá trị |
|---|---|
| Giai đoạn | 1 |
| Phụ thuộc | V4-03 (thông báo lỗi), V4-04 (lượt) |
| Effort | M |
| Xử lý | C2 (chủ dự án báo: trả lời sau đăng nhập không có giọng, chữ chạy nhanh) |
| Skill | `react-patterns`, `react-testing`, `e2e-testing`, `frontend-a11y` |

## 1. Mục tiêu (kiểm được) — quyết định F12 (14/10)
1. Sau đăng nhập **không tự gửi** câu chờ nữa. Về trang Nàng Tấm ⇒ thẻ "Câu hỏi của bạn: “…”" + **[Hỏi Nàng Tấm]** + **[Bỏ]**. Bấm Hỏi ⇒ có giọng đọc, chữ chạy theo giọng (giống gửi câu bình thường).
2. Câu chờ lưu `localStorage`, giữ **24 giờ**, còn khi đóng tab / tắt máy; đăng xuất ⇒ xoá.
3. Đủ 13 ca ngách ở mục 4.7 cho kết quả đúng.

## 2. Hiện trạng (đã xác minh)
- `frontend/src/lib/pendingChat.ts`: `sessionStorage`, key `vitale:pendingChat`, `{ text, createdAt }`, TTL 30 phút; hàm `savePendingChat`, `getPendingChat`, `clearPendingChat`.
- `frontend/src/components/Chat/CompanionInput.tsx` `handleSend`: khách (`quota.mode === 'guest_demo'`) ⇒ `savePendingChat(trimmed)` ⇒ `window.location.assign(<trang đăng nhập>?returnTo=…)`. Có prop `initialValue` để điền sẵn ô nhập.
- `frontend/src/context/ChatContext.tsx` (~dòng 624–632, chú thích "V3-08: sau đăng nhập, gửi 1 lần câu hỏi đã lưu"): effect theo `quota?.mode` ⇒ `getPendingChat()` ⇒ `clearPendingChat()` ⇒ `sendMessageRef.current(pending)` **tự gửi**.
- `sendMessage` (~dòng 434) kiểu `async (text, prefillAnswer?, displayText?) => void`.
- **Nguyên nhân lỗi**: trang vừa tải lại sau chuyển hướng chưa có thao tác của người dùng ⇒ trình duyệt chặn phát âm thanh ⇒ `lib/tts.ts` `playUntilEnd` bị reject ⇒ `pump` đặt `l.blocked = true` ⇒ thôi đọc; `revealLimit` trả `null` khi `blocked` ⇒ chữ hiện hết theo tốc độ stream.
- `frontend/src/components/Canvas.tsx` `onLogout` (~dòng 155–161): `sessionStorage.removeItem('vitale:pendingChat')`.
- Ô nhập màn Nàng Tấm: `CompanionChatOverlay.tsx` / `CompanionPanel.tsx` (đọc file để xác định chỗ render `CompanionInput`).
- E2E mẫu: `frontend/e2e/chat-guest.spec.ts`.

## 3. Phạm vi file
- `frontend/src/lib/pendingChat.ts` (+ TẠO `frontend/src/lib/__tests__/pendingChat.test.ts`)
- `frontend/src/context/ChatContext.tsx`
- TẠO `frontend/src/components/Chat/PendingQuestionCard.tsx` (+ test)
- `frontend/src/components/Chat/CompanionChatOverlay.tsx` và/hoặc `CompanionPanel.tsx` (chỗ render ô nhập)
- `frontend/src/components/Canvas.tsx` (chỉ dòng xoá câu chờ khi đăng xuất)
- Mọi file gọi `sendMessage` nếu TypeScript báo lỗi do đổi kiểu trả về (chỉ sửa kiểu, không đổi hành vi)
- `frontend/src/lib/locales/en.ts`, `vi.ts`; `frontend/e2e/chat-guest.spec.ts`; `docs/v4/PROGRESS.md`

## 4. Các bước
1. **`pendingChat.ts`**: chuyển sang `localStorage`, giữ key `vitale:pendingChat` và dạng `{ text, createdAt }`; `TTL_MS = 24 * 60 * 60 * 1000`; quá hạn ⇒ xoá, trả `null`. `getPendingChat` lần đầu thấy key cũ trong `sessionStorage` ⇒ chuyển sang `localStorage` (giữ `createdAt` cũ) rồi xoá bản cũ. Thêm `subscribePendingChat(cb): () => void` nghe `window` sự kiện `storage` với `e.key === 'vitale:pendingChat'`. Mọi truy cập trong `try/catch`.
2. **`ChatContext.tsx`**:
   - **Xoá** effect tự gửi.
   - State `pendingQuestion: string | null`, cập nhật khi mount, khi `quota?.mode` đổi, khi `subscribePendingChat` báo.
   - `askPendingQuestion(): Promise<void>` = lấy text ⇒ `clearPendingChat()` ⇒ `setPendingQuestion(null)` ⇒ `const ok = await sendMessage(text)` ⇒ `ok === false` ⇒ `savePendingChat(text)` + `setPendingQuestion(text)`.
   - `dismissPendingQuestion()` = `clearPendingChat()` + `setPendingQuestion(null)`.
   - `sendMessage` trả `Promise<boolean>`: `true` khi server đã nhận câu (đã nhận sự kiện SSE đầu tiên hoặc trả lời xong, hoặc đường `prefillAnswer`), `false` khi dừng sớm (rỗng, đang bận, HTTP 4xx/5xx, mất mạng). Đưa `pendingQuestion`, `askPendingQuestion`, `dismissPendingQuestion` vào context value + type.
3. **`PendingQuestionCard.tsx`**: hiện khi `pendingQuestion` có **và** `quota.mode` là `member_trial` hoặc `premium`. Nội dung: tiêu đề `t.chat.pending.title` ("Your question" / "Câu hỏi của bạn"), câu hỏi (cắt 200 ký tự + "…"), nút chính `t.chat.pending.ask` ("Ask Nàng Tấm" / "Hỏi Nàng Tấm") gọi `askPendingQuestion`, nút phụ `t.chat.pending.dismiss` ("Dismiss" / "Bỏ"). 2 nút cao ≥ 44 px, `type="button"`, vùng thẻ `aria-live="polite"`. Màu/kiểu theo các chip hiện có của khung chat (đọc `GuestDemo.tsx` để lấy class), không thêm thư viện.
4. Đặt thẻ ngay **trên** ô nhập ở màn Nàng Tấm (cả mobile và PC), không che cổ áo búp bê (giữ bố cục quyết định 14/10).
5. **Khách chưa đăng nhập** quay lại màn chat mà còn câu chờ ⇒ truyền `initialValue={pendingQuestion}` cho `CompanionInput` (điền sẵn), không hiện thẻ.
6. **`Canvas.tsx`** `onLogout`: thay dòng `sessionStorage.removeItem('vitale:pendingChat')` bằng `clearPendingChat()` (import từ `@/lib/pendingChat`).
7. **Bảng ca ngách** (phải đúng hết):

   | # | Tình huống | Kết quả |
   |---|---|---|
   | 1 | Gõ câu, đóng tab / tắt máy, đăng nhập trong 24 giờ | Thẻ hiện, Hỏi được |
   | 2 | Đăng ký ⇒ mở link xác minh ở tab khác ⇒ đăng nhập | Thẻ hiện |
   | 3 | Google / Facebook cùng tab | Thẻ hiện |
   | 4 | Chưa xác minh email, bấm Hỏi | Thông báo xác minh (V4-03), câu được giữ |
   | 5 | Hết lượt, bấm Hỏi | Modal hết lượt + nút Premium; câu được giữ, không trừ lượt |
   | 6 | Máy dùng chung | Không tự gửi; đăng xuất xoá câu chờ |
   | 7 | 2 tab | Hỏi ở tab A ⇒ thẻ tab B biến mất, không gửi 2 lần |
   | 8 | Mất mạng / AI lỗi | Báo lỗi như hiện tại; câu được giữ, thẻ hiện lại |
   | 9 | Khách gõ rồi không đăng nhập, quay lại màn chat | Câu điền sẵn trong ô nhập |
   | 10 | Đổi ngôn ngữ trang trước khi bấm | Hỏi bằng ngôn ngữ lúc bấm |
   | 11 | Trình duyệt chặn lưu trữ | Không lưu; không lỗi |
   | 12 | Quá 24 giờ | Xoá lặng lẽ, không thẻ |
   | 13 | Có câu chờ, khách tự gõ câu khác | Gửi bình thường; thẻ còn tới khi Hỏi/Bỏ |

## 5. Test
- Jest `pendingChat.test.ts`: lưu/đọc; giả `Date.now` +24h+1ms ⇒ `null` và key bị xoá; key cũ trong `sessionStorage` được chuyển; `subscribePendingChat` gọi callback với sự kiện `storage` đúng key, không gọi với key khác; `localStorage.setItem` ném lỗi ⇒ không văng.
- Jest `ChatContext` / `PendingQuestionCard`: đổi `quota.mode` từ `guest_demo` sang `member_trial` **không** gọi fetch `/chat/stream`; bấm Hỏi ⇒ gọi đúng 1 lần; `sendMessage` trả `false` ⇒ câu được lưu lại; bấm Bỏ ⇒ key bị xoá.
- Playwright (thêm vào `e2e/chat-guest.spec.ts`): khách gõ câu ⇒ bị chuyển sang đăng nhập ⇒ đăng nhập `dev@vitale.vn` / `DevPass123!` ⇒ về trang Nàng Tấm thấy thẻ ⇒ bấm Hỏi ⇒ có request `/api/v1/chat/tts` và sau 1 giây chữ trả lời chưa hiện hết.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `npm test -- pendingChat PendingQuestionCard ChatContext` | PASS |
| `npx playwright test e2e/chat-guest.spec.ts` | PASS |
| `scripts/verify.ps1` | PASS |
| Tay trên iPhone Safari + Chrome Android: ca 1, 5, 7 | Đúng bảng |

## 7. Việc chủ dự án làm tay
Deploy FE; thử tay dòng cuối bảng 6.

## 8. Commit
`fix(chat): V4-05 câu hỏi chờ sau đăng nhập thành thẻ "Hỏi Nàng Tấm" 1 chạm (có giọng), lưu 24 giờ`
