# TASK-23 — Dọn frontend: React keys, a11y label, Suspense, dead code

| | |
|---|---|
| **Mức độ** | 🟡 MEDIUM / 🟢 LOW |
| **Nhóm** | Frontend |
| **Phụ thuộc** | Không |
| **Ước lượng** | 1.5 giờ |

---

## 1. Vấn đề

Gom 4 vấn đề nhỏ, độc lập, cùng chạm vào frontend:

| # | Vấn đề | File | Mức |
|---|---|---|---|
| A | React key sinh bằng biến đếm `key++` | `MessageBubble.tsx` dòng 18, 36, 49, 62, 82 | MEDIUM-12 |
| B | Input chat chỉ có `aria-label`, thiếu `<label htmlFor>` | `CompanionInput.tsx` dòng 50–66 | MEDIUM-13 |
| C | `CanvasWrapper` (React Three Fiber) không bọc `Suspense` | `app/page.tsx` dòng 12 | LOW-3 |
| D | `lib/api/auth.ts` là dead code, gọi sai đường dẫn API | `lib/api/auth.ts` | BASELINE B7 |

---

## 2. File bị ảnh hưởng

- `frontend/src/components/Chat/MessageBubble.tsx`
- `frontend/src/components/Chat/CompanionInput.tsx`
- `frontend/src/app/page.tsx`
- `frontend/src/lib/api/auth.ts` — **XOÁ**

---

## 3. Các bước thực hiện

### A. `MessageBubble.tsx` — key ổn định theo nội dung

Hàm `renderMarkdown` dùng `let key = 0;` rồi `key++` cho mọi block. Trong một lần render thì giá trị này xác định, nhưng khi nội dung thay đổi (streaming token từng phần), các block **dịch chuyển chỉ số** ⇒ React ghép sai element cũ với nội dung mới ⇒ re-render thừa và có thể nhấp nháy.

#### A1 — Bỏ biến đếm

**BEFORE** (dòng 14–18):
```tsx
function renderMarkdown(text: string, isUserBubble = false): React.ReactNode[] {
  const lines = text.split('\n');
  const blocks: React.ReactNode[] = [];
  let i = 0;
  let key = 0;
```
**AFTER**:
```tsx
function renderMarkdown(text: string, isUserBubble = false): React.ReactNode[] {
  const lines = text.split('\n');
  const blocks: React.ReactNode[] = [];
  let i = 0;
```

#### A2 — Key theo loại block + chỉ số dòng

Chỉ số dòng (`i`) ổn định hơn nhiều so với thứ tự block, vì nội dung chỉ được **thêm vào cuối** khi streaming.

**BEFORE** (bảng, dòng 36):
```tsx
      blocks.push(<MarkdownTable key={key++} lines={tableLines} isUserBubble={isUserBubble} />);
```
**AFTER**:
```tsx
      blocks.push(<MarkdownTable key={`table-${tableStart}`} lines={tableLines} isUserBubble={isUserBubble} />);
```
Cần ghi lại vị trí bắt đầu — sửa khối bao quanh:
```tsx
    if (line.trim().startsWith('|') && line.trim().endsWith('|')) {
      const tableStart = i;                       // ← THÊM DÒNG NÀY
      const tableLines: string[] = [];
      while (i < lines.length && lines[i].trim().startsWith('|') && lines[i].trim().endsWith('|')) {
        tableLines.push(lines[i]);
        i++;
      }
      blocks.push(<MarkdownTable key={`table-${tableStart}`} lines={tableLines} isUserBubble={isUserBubble} />);
      continue;
    }
```

**BEFORE** (heading, dòng 49):
```tsx
      blocks.push(<div key={key++} className={className}>{renderInline(content, isUserBubble)}</div>);
      i++;
```
**AFTER**:
```tsx
      blocks.push(<div key={`heading-${i}`} className={className}>{renderInline(content, isUserBubble)}</div>);
      i++;
```

**BEFORE** (danh sách không thứ tự, dòng 55–71):
```tsx
    if (/^[-*]\s+/.test(line.trim())) {
      const items: string[] = [];
      while (i < lines.length && /^[-*]\s+/.test(lines[i].trim())) {
        items.push(lines[i].trim().replace(/^[-*]\s+/, ''));
        i++;
      }
      blocks.push(
        <ul key={key++} className="my-1.5 ml-1 space-y-1 list-none">
```
**AFTER**:
```tsx
    if (/^[-*]\s+/.test(line.trim())) {
      const listStart = i;                        // ← THÊM DÒNG NÀY
      const items: string[] = [];
      while (i < lines.length && /^[-*]\s+/.test(lines[i].trim())) {
        items.push(lines[i].trim().replace(/^[-*]\s+/, ''));
        i++;
      }
      blocks.push(
        <ul key={`ul-${listStart}`} className="my-1.5 ml-1 space-y-1 list-none">
```

**BEFORE** (danh sách có thứ tự, dòng 75–82):
```tsx
    if (/^\d+\.\s+/.test(line.trim())) {
      const items: string[] = [];
      while (i < lines.length && /^\d+\.\s+/.test(lines[i].trim())) {
        items.push(lines[i].trim().replace(/^\d+\.\s+/, ''));
        i++;
      }
      blocks.push(
        <ol key={key++} className="my-1.5 ml-1 space-y-1 list-none counter-reset-[item]">
```
**AFTER**:
```tsx
    if (/^\d+\.\s+/.test(line.trim())) {
      const listStart = i;                        // ← THÊM DÒNG NÀY
      const items: string[] = [];
      while (i < lines.length && /^\d+\.\s+/.test(lines[i].trim())) {
        items.push(lines[i].trim().replace(/^\d+\.\s+/, ''));
        i++;
      }
      blocks.push(
        <ol key={`ol-${listStart}`} className="my-1.5 ml-1 space-y-1 list-none counter-reset-[item]">
```

#### A3 — Mọi `key={key++}` còn lại

```powershell
cd C:\Users\Admin\Desktop\ViTale\frontend
Select-String -Path src\components\Chat\MessageBubble.tsx -Pattern "key\+\+|let key"
```
Với mỗi chỗ còn sót, dùng cùng công thức: `key={"<loại>-" + <chỉ số dòng bắt đầu>}`.

> Key **bên trong** danh sách (`key={j}` ở dòng 64 và 84) giữ nguyên — trong phạm vi một `<ul>`/`<ol>` thì chỉ số phần tử đã ổn định.

---

### B. `CompanionInput.tsx` — thêm `<label htmlFor>`

`aria-label` đủ cho trình đọc màn hình, nhưng `<label htmlFor>` còn cho phép **bấm vào nhãn để focus vào ô nhập** và được hỗ trợ tốt hơn bởi phần mềm điều khiển bằng giọng nói ("click Chat input"). WCAG 2.1 tiêu chí 3.3.2 (Labels or Instructions) khuyến nghị nhãn thật.

**BEFORE** (dòng 50–66 khoảng):
```tsx
      <div className="flex items-center gap-2 max-w-3xl mx-auto">
        <input
          ref={inputRef}
          type="text"
          value={text}
          onChange={(e) => setText(e.target.value)}
          onKeyDown={handleKeyDown}
          placeholder={placeholder}
          disabled={isStreaming}
          aria-label="Chat input"
          className="flex-1 px-4 py-3 rounded-full
```
**AFTER**:
```tsx
      <div className="flex items-center gap-2 max-w-3xl mx-auto">
        <label htmlFor="chat-input" className="sr-only">
          {language === 'vi' ? 'Nhập câu hỏi cho Mai' : 'Type your message to Mai'}
        </label>
        <input
          id="chat-input"
          ref={inputRef}
          type="text"
          value={text}
          onChange={(e) => setText(e.target.value)}
          onKeyDown={handleKeyDown}
          placeholder={placeholder}
          disabled={isStreaming}
          aria-label={language === 'vi' ? 'Nhập câu hỏi cho Mai' : 'Type your message to Mai'}
          className="flex-1 px-4 py-3 rounded-full
```

> Giữ cả `aria-label` lẫn `<label>`: khi cả hai cùng có, `aria-label` thắng về tên gọi cho trình đọc màn hình, còn `<label htmlFor>` cho hành vi bấm-để-focus. Đặt **cùng một chuỗi** để không có hai tên khác nhau cho cùng một ô.
> Nhãn đa ngữ theo `language` đã có sẵn trong component (dùng ở `placeholder`).

#### B1 — Kiểm tra class `sr-only` tồn tại

Tailwind 4 có sẵn `sr-only`. Xác nhận:
```powershell
Select-String -Path src\app\globals.css -Pattern "@import|@tailwind"
```
Nếu dùng `@import "tailwindcss";` thì `sr-only` có sẵn — không cần làm gì thêm.

---

### C. `app/page.tsx` — bọc `Suspense`

`CanvasWrapper` kéo theo `@react-three/fiber` + `three` (~600KB) và dựng cả cảnh 3D. Không có `Suspense`, người dùng thấy màn hình trắng cho tới khi mọi thứ sẵn sàng.

**BEFORE** (toàn bộ file):
```tsx
import type { Metadata } from 'next';
import CanvasWrapper from '../components/CanvasWrapper';

export const metadata: Metadata = {
  title: 'ViTale — Hành trình Văn hoá Việt',
  description: 'Khám phá văn hoá Hà Nội qua bộ sưu tập búp bê dân tộc và nhân vật 3D AI.',
};

export default function Home() {
  return (
    <main>
      <CanvasWrapper />
    </main>
  );
}
```

**AFTER**:
```tsx
import type { Metadata } from 'next';
import { Suspense } from 'react';
import CanvasWrapper from '../components/CanvasWrapper';

export const metadata: Metadata = {
  title: 'ViTale — Hành trình Văn hoá Việt',
  description: 'Khám phá văn hoá Hà Nội qua bộ sưu tập búp bê dân tộc và nhân vật 3D AI.',
};

function SceneFallback() {
  return (
    <div
      role="status"
      aria-live="polite"
      className="flex min-h-screen w-full flex-col items-center justify-center gap-4 bg-[#f5f3ef]"
    >
      <div
        className="h-10 w-10 animate-spin rounded-full border-2 border-[#c9a76d] border-t-transparent"
        aria-hidden="true"
      />
      <p className="text-sm text-[#0f3a2c]">Đang tải trải nghiệm 3D…</p>
    </div>
  );
}

export default function Home() {
  return (
    <main>
      <Suspense fallback={<SceneFallback />}>
        <CanvasWrapper />
      </Suspense>
    </main>
  );
}
```

> Màu lấy từ `DEFAULT_THEME` trong `CanvasWrapper.tsx` (dòng 11–17) để fallback không bị "nháy màu" khi cảnh 3D hiện ra.
> `role="status"` + `aria-live="polite"` để trình đọc màn hình thông báo trạng thái đang tải.

---

### D. XOÁ `lib/api/auth.ts`

File này:
- **Không được import ở đâu cả** (đã kiểm chứng bằng grep toàn bộ `src/`)
- Gọi `/api/auth/login` trong khi backend là `/api/v1/auth/login` ⇒ nếu có ai dùng nhầm sẽ nhận 404
- Khai báo interface `LoginResponse` với `accessToken` — backend không hề trả field tên đó
- Trùng chức năng với `lib/api.ts` (file thật đang dùng)

Kiểm tra lại lần cuối rồi xoá:
```powershell
cd C:\Users\Admin\Desktop\ViTale\frontend
Select-String -Path src\**\*.ts, src\**\*.tsx -Pattern "api/auth'|api/auth\"" |
  Where-Object { $_.Path -notmatch "node_modules" -and $_.Path -notmatch "lib\\api\\auth.ts" }
# → phải RỖNG

Remove-Item src\lib\api\auth.ts
Remove-Item src\lib\api -Recurse -ErrorAction SilentlyContinue   # nếu thư mục đã rỗng
```

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Dùng `key={Math.random()}` | Remount mọi node mỗi lần render — tệ hơn hẳn `key++` | Dùng chỉ số dòng |
| Quên thêm `const tableStart = i;` trước vòng `while` | `i` đã bị tăng ⇒ key trỏ sai dòng | Thêm đủ 3 biến `*Start` |
| Đổi `key={j}` bên trong `<ul>`/`<ol>` | Không cần thiết, tăng rủi ro | Giữ nguyên |
| Đặt `<label>` mà không có `sr-only` | Nhãn hiện ra giữa giao diện chat | Giữ `className="sr-only"` |
| `aria-label` và `<label>` ghi khác chữ | Hai tên cho một ô ⇒ trình đọc màn hình gây nhầm | Dùng chung một chuỗi |
| Dùng `Suspense` ở Client Component sai cách | Fallback không bao giờ hiện | `page.tsx` là Server Component — đúng chỗ |
| Xoá `lib/api/auth.ts` khi còn chỗ import | Build fail | Grep trước khi xoá |

---

## 5. Rollback

```powershell
cd C:\Users\Admin\Desktop\ViTale
git checkout -- frontend/src
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Tĩnh

```powershell
cd C:\Users\Admin\Desktop\ViTale\frontend
npx tsc --noEmit
# → 0 error

npx eslint src
# → 0 error (đặc biệt không còn cảnh báo react/no-array-index-key nếu rule bật)

Select-String -Path src\components\Chat\MessageBubble.tsx -Pattern "key\+\+|let key"
# → phải RỖNG

Test-Path src\lib\api\auth.ts
# → False

npm run build
# → Compiled successfully
```

### 6.2 Test hiện có vẫn pass

```powershell
npm test
# → số failed KHÔNG tăng
# MessageBubble.test.tsx và CompanionInput.test.tsx phải PASS
```

### 6.3 Kiểm chứng a11y (B)

Thêm vào `src/components/Chat/__tests__/CompanionInput.test.tsx`:

```tsx
it('ô nhập được liên kết với một label thật', () => {
  render(<CompanionInput />);   // giữ đúng cách render mà file test đang dùng

  // getByLabelText tìm qua <label htmlFor> HOẶC aria-label — cả hai đều phải trỏ cùng một ô
  const input = screen.getByLabelText(/Nhập câu hỏi cho Mai|Type your message to Mai/i);
  expect(input).toBeInTheDocument();
  expect(input.tagName).toBe('INPUT');
  expect(input).toHaveAttribute('id', 'chat-input');
});
```

Kiểm chứng thủ công trên trình duyệt:
1. Mở DevTools → tab Elements → chọn ô nhập chat
2. Tab **Accessibility**: trường **Name** phải có giá trị, nguồn là `label` hoặc `aria-label`
3. Chạy Lighthouse → Accessibility: mục "Form elements have associated labels" phải **pass**

### 6.4 Kiểm chứng React keys (A)

1. Mở app, vào màn hình chat
2. DevTools → React DevTools → bật **Highlight updates when components render**
3. Gửi một tin nhắn dài có markdown (heading + bullet list + bảng)
4. KỲ VỌNG: trong lúc streaming, **chỉ block cuối** nhấp nháy, không phải toàn bộ bong bóng tin nhắn
   ❌ Nếu mọi block đều nháy ⇒ key vẫn chưa ổn định

### 6.5 Kiểm chứng Suspense (C)

1. DevTools → tab Network → chọn throttling **Slow 3G**
2. Tải lại trang chủ
3. KỲ VỌNG: thấy spinner và chữ "Đang tải trải nghiệm 3D…" **trước khi** cảnh 3D hiện ra — không còn màn hình trắng

### 6.6 Dead code đã biến mất (D)

```powershell
git status
# → deleted: frontend/src/lib/api/auth.ts

Select-String -Path src\**\*.ts, src\**\*.tsx -Pattern "accessToken" |
  Where-Object { $_.Path -notmatch "node_modules" }
# → phải RỖNG (interface duy nhất khai báo field này đã bị xoá)
```

---

## 7. Commit

```
fix(web): stable list keys, a real chat input label, Suspense, dead code

- MessageBubble: renderMarkdown keyed blocks off a mutating counter, so
  streamed content shifted indices and React re-paired old elements with new
  content. Key by block type plus the starting line index instead.
- CompanionInput: the chat field had only aria-label, so clicking a label to
  focus it and voice-control targeting did not work. Add a sr-only
  <label htmlFor="chat-input"> with the same string.
- page.tsx: wrap CanvasWrapper (react-three-fiber, ~600KB) in Suspense with a
  themed, aria-live fallback instead of a white screen.
- Delete src/lib/api/auth.ts: imported nowhere, called /api/auth/* instead of
  /api/v1/auth/*, and declared an accessToken field the API never returns.

Refs: MEDIUM-12, MEDIUM-13, LOW-3, BASELINE B7
```
