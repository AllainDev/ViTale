# TASK-V12 — Trợ lý 3D: đổi giữa các búp bê đã sở hữu (model + tên nhân vật)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 |
| Phụ thuộc | V11 |
| Effort | M |
| Xử lý | D5 |

## 1. Mục tiêu (kiểm được)
1. Màn Trợ lý 3D luôn hiện model của **búp bê đang chọn** (URL R2 từ `GET /me/dolls`), không còn cứng `nangtam.glb` (chỉ dùng làm dự phòng khi búp bê không có model).
2. Nút chọn búp bê ở thanh trên: mở danh sách búp bê đã sở hữu (ảnh, tên, "Đang trò chuyện"); chọn ⇒ đổi model ngay (có trạng thái tải), lưu lên server (`PUT /me/active-doll`).
3. Chỉ sở hữu 1 búp bê ⇒ nút vẫn hiện tên/ảnh nhưng không mở danh sách (không gây nhầm), kèm link "Mở khoá thêm búp bê" → máy quét.
4. Vào từ `?unlocked={productId}` (V11) ⇒ chọn đúng búp bê đó.
5. Tên nhân vật trong chat = tên búp bê đang chọn (backend kiểm quyền sở hữu, mặc định "Nàng Tấm").
6. Chưa sở hữu búp bê nào ⇒ giữ màn chặn hiện tại (nút quét QR) — nhưng dựa trên `/me/dolls` thay vì `/gamification/status`.

## 2. Phạm vi file
TẠO
- `frontend/src/context/ActiveDollContext.tsx`
- `frontend/src/components/Chat/DollSwitcher.tsx` (+ `__tests__/DollSwitcher.test.tsx`)
SỬA
- `frontend/src/components/Chat/CompanionTopBar.tsx` (đặt `DollSwitcher` bên trái tiêu đề)
- `frontend/src/components/Chat/AvatarStage.tsx` (nhận `modelUrl`, `modelScale`, `modelPositionY` từ context, truyền xuống `AvatarRenderer`; key theo URL để remount sạch khi đổi)
- `frontend/src/components/Chat/CompanionPanel.tsx` (bọc `ActiveDollProvider` nếu provider không đặt ở Canvas — chọn 1 chỗ)
- `frontend/src/components/Canvas.tsx` (CHỈ effect `chatBlocked` dòng ~347–358: dùng `dollsApi.mine()`; đọc `?unlocked=`)
- `frontend/src/context/ChatContext.tsx` (gửi `dollProductId` trong body `/chat/stream` và `/chat/message` nếu có)
- `frontend/src/lib/locales/vi.ts`, `en.ts` (nhóm `dollSwitcher`)
- `backend/Application/DTOs/Chat/SendChatMessageRequest.cs` (+ `Guid? DollProductId`)
- `backend/Application/Services/ChatPromptBuilder.cs` (thêm `PersonaName` vào `ChatPromptContext`, thay chữ "Nàng Tấm" trong 2 khối persona + câu PROMPT INJECTION bằng `{persona}` khi build; mặc định "Nàng Tấm")
- `backend/WebApi/Controllers/ChatController.cs` (2 chỗ dựng `ctx`: nếu `request.DollProductId` có ⇒ `IDollOwnershipService.GetMineAsync`, sở hữu thì `PersonaName = NameVi ?? NameEn`, không thì bỏ qua — KHÔNG báo lỗi)
- `backend/Application.Tests/Services/ChatPromptBuilderTests.cs` (thêm 1 test persona)

## 3. Các bước

### 3.1 `ActiveDollContext`
```ts
interface ActiveDollState {
  status: 'loading' | 'ready' | 'none' | 'error';
  dolls: OwnedDoll[];
  active: OwnedDoll | null;
  select: (productId: string) => Promise<void>;
  reload: () => Promise<void>;
}
```
- `reload()`: `dollsApi.mine()` ⇒ `dolls`; `activeId = override ?? res.activeDollId`; `override` = `?unlocked=` (đọc 1 lần khi mount, sau đó `history.replaceState` xoá tham số). 0 búp bê ⇒ `'none'`.
- `select(id)`: optimistic `setActive(id)`, gọi `dollsApi.setActive(id)`; lỗi ⇒ trả về búp bê cũ + ném lỗi cho UI hiện `userMessage`.
- Chỉ chạy khi `useAuth().isAuthenticated`.
- Preload: khi `dolls` có, gọi `useGLTF.preload(url)` cho model KHÔNG phải active (import `useGLTF` từ `@react-three/drei` — chỉ trong client, trong `useEffect`).

### 3.2 `DollSwitcher`
- Nút: ảnh tròn 32 px (`coverImageUrl`, dự phòng chữ cái đầu) + tên (theo ngôn ngữ: VI `nameVi ?? nameEn`, EN `nameEn`) + mũi tên xuống (ẩn nếu chỉ 1 búp bê). `aria-haspopup="listbox"`, `aria-expanded`.
- Danh sách: mobile = bottom sheet (`fixed inset-x-0 bottom-0 rounded-t-3xl`), ≥ sm = popover dưới nút (`absolute top-full mt-2 w-72`). Nền kính: `bg-white/75 backdrop-blur-xl border border-white/60 shadow-xl`.
  Mỗi mục: ảnh 48 px, tên, ngày mở khoá (`Intl.DateTimeFormat` theo ngôn ngữ), nhãn "Đang trò chuyện" cho mục active; `role="option"`, `aria-selected`. Bàn phím: ↑/↓, Enter, Esc đóng, focus trả về nút.
  Cuối danh sách: link "Mở khoá thêm búp bê" ⇒ mở QRScanner (callback prop `onScanMore`).
- Đổi búp bê đang có câu trả lời stream: chờ stream xong (đọc `isSpeaking`/`isReasoning` từ `useChat`) — nếu đang bận thì nút disabled kèm tooltip `dollSwitcher.busy`.

### 3.3 `AvatarStage`
- `const { active } = useActiveDoll();` ⇒ `modelUrl = active?.model?.url` (undefined ⇒ AvatarRenderer tự dùng mặc định), `modelScale = active?.model?.scale ?? 2.0`, `modelPositionY = active?.model?.positionY ?? -1.2`.
- `<AvatarRenderer key={modelUrl ?? 'default'} … />` để đổi model không trộn animation cũ.
- Trong lúc model mới tải: lớp phủ mờ + spinner nhỏ "Đang gọi {name}…" (dùng `onAvatarLoaded` để tắt).

### 3.4 Canvas (effect `chatBlocked`)
```ts
useEffect(() => {
  if (activeScreen !== 'assistant' || !user) return;
  dollsApi.mine().then(r => setChatBlocked(r.dolls.length === 0)).catch(() => setChatBlocked(true));
}, [activeScreen, user]);
```
Bỏ `currentLanguage` khỏi deps (không liên quan). Sau khi quét QR thành công trong app, gọi `reload()` của context (nếu provider ở Canvas) hoặc full navigation như V11.

### 3.5 Backend persona
`ChatPromptContext` thêm `public string PersonaName { get; init; } = "Nàng Tấm";`. Trong builder, nơi ghép persona: `.Replace("Nàng Tấm", ctx.PersonaName)` CHỈ áp lên 2 khối persona + câu PROMPT INJECTION (KHÔNG áp lên kiến thức KB).
Validate `PersonaName`: cắt 40 ký tự, bỏ ký tự xuống dòng (chống chèn prompt qua tên sản phẩm do admin nhập).
Test mới: `PersonaName = "Cô Thắm"` ⇒ prompt chứa "Bạn là Cô Thắm" và không chứa "Bạn là Nàng Tấm"; mặc định vẫn chứa "Nàng Tấm" (test cũ xanh).

### 3.6 Bản dịch `dollSwitcher`
`label` "Chọn búp bê" / "Choose your doll" · `current` "Đang trò chuyện" / "Chatting now" · `unlockMore` "Mở khoá thêm búp bê" / "Unlock another doll" ·
`unlockedOn` "Mở khoá {date}" / "Unlocked {date}" · `loading` "Đang gọi {name}…" / "Calling {name}…" · `busy` "Đợi nàng nói xong nhé" / "Wait until she finishes".

## 4. Test
`DollSwitcher.test.tsx` (mock context): 1 búp bê ⇒ không có `listbox` khi bấm; 2 búp bê ⇒ mở listbox, `aria-selected` đúng, bấm mục 2 gọi `select('id2')`; Esc đóng; nhãn theo ngôn ngữ EN/VI.
Backend: test persona ở 3.5.

## 5. Kiểm chứng
| Thao tác | Mong đợi |
|---|---|
| `npx tsc --noEmit && npm run lint && npm test && npm run build`; `dotnet test Application.Tests` | PASS |
| Tài khoản có 2 búp bê (tạo búp bê thứ 2 + model khác, ví dụ `avatar.glb`, qua V09; mở khoá bằng 2 mã) | đổi qua lại thấy 2 model khác nhau; F5 vẫn giữ búp bê vừa chọn; đăng nhập máy khác cũng giữ |
| Hỏi "Bạn tên gì?" sau khi đổi | trả lời theo tên búp bê đang chọn |
| Network | không còn request `nangtam.glb` khi búp bê có model R2 |

## 6. Commit
`feat(assistant): V12 đổi giữa các búp bê đã sở hữu trong Trợ lý 3D, tên nhân vật theo búp bê`
