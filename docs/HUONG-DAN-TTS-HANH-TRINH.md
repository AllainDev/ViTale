# Giao việc: sinh giọng Tấm (MiniMax TTS) cho trang Hành trình

> Giao cho Claude Code (CLI). Đọc hết file này trước khi làm. Làm đúng phạm vi, không sửa thứ khác.

## 1. Mục tiêu

Trên trang một điểm dừng (`/{lang}/journey/{tour}/{stop}`), hộp thoại **Tấm kể** đọc:

1. **Lời mở đầu** của điểm khi khách vào trang.
2. **Một câu ngắn cho mỗi giác quan** khi vòng ngũ hành xoay tới giác quan đó (5 câu/điểm).

Khách chưa đăng nhập gọi `/chat/tts` sẽ bị 401, nên mọi câu phải có **MP3 làm sẵn** trong `frontend/public/audio/journey/`. Giọng phải giống chatbot: dùng đúng dịch vụ MiniMax mà backend đang dùng.

## 2. Giọng: dùng lại backend, không gọi MiniMax trực tiếp

Backend đã có `backend/Infrastructure/Services/MiniMaxTtsService.cs`:

- model `speech-2.6-turbo` (biến `MINIMAX_TTS_MODEL`)
- giọng `Vietnamese_kindhearted_girl` (biến `MINIMAX_TTS_VOICE`)
- `language_boost`: `"vi"` ⇒ Vietnamese, `"en"` ⇒ English

Nên script **gọi `POST {API}/chat/tts` với body `{ "text": "...", "language": "vi" | "en" }`**, đăng nhập giống `frontend/scripts/gen-static-tts.ts` (biến `TTS_GEN_EMAIL`, `TTS_GEN_PASSWORD`, tuỳ chọn `TTS_GEN_API`). Như vậy giọng Tấm ở Hành trình và ở chatbot là một, và lượt dùng tính vào trần TTS của tài khoản.

**Không** mở, in hay đọc `.env`, `.env.local`, `.env.prod`. Không cần `MINIMAX_API_KEY` ở máy dev.

## 3. Câu nào cần đọc

Nguồn duy nhất là các file `frontend/src/content/journey/*.json`, **chỉ tour có `"published": true`**.

Với mỗi điểm (`stops[]`) và mỗi ngôn ngữ (`en`, `vi`):

| Khoá (`key`) | Trường trong JSON | Khi nào phát |
|---|---|---|
| `intro` | `stop.tamStory` | khách vào trang điểm |
| `moc` | `stop.senses[element="moc"].tam` | vòng xoay tới Mộc · Thị giác |
| `hoa` | `stop.senses[element="hoa"].tam` | Hỏa · Vị giác |
| `tho` | `stop.senses[element="tho"].tam` | Thổ · Xúc giác |
| `kim` | `stop.senses[element="kim"].tam` | Kim · Khứu giác |
| `thuy` | `stop.senses[element="thuy"].tam` | Thủy · Thính giác |

⇒ 6 câu × 2 ngôn ngữ = **12 file / điểm**, 48 file / tour 4 điểm.

> Trường `senses[]` thuộc bản thiết kế ngũ hành mới. Nếu JSON chưa có `senses`, **dừng lại và báo**: chỉ sinh `intro`, không tự viết câu.

Ước lượng: mỗi câu 60–200 ký tự ⇒ khoảng 6.000 ký tự / tour (cả 2 ngôn ngữ). Trần là 20.000 ký tự/ngày cho mỗi tài khoản, đã gồm cả `gen-static-tts` (khoảng 5.300). Script phải **in tổng ký tự trước khi gọi** và **bỏ qua file đã có, nếu câu không đổi** (xem mục 5) để không tốn lại.

## 4. Việc cần làm

### 4.1 Script mới `frontend/scripts/gen-journey-tts.ts`

**Không** sửa `gen-static-tts.ts`: script đó xoá toàn bộ `public/audio/tts/*.mp3` mỗi lần chạy.

- Đọc mọi `src/content/journey/*.json`, lọc `published`.
- Mỗi câu ⇒ `public/audio/journey/{tour}/{stop}-{key}-{lang}.mp3`
  (ví dụ `public/audio/journey/north-spring/van-mieu-moc-vi.mp3`).
- Gọi `/chat/tts` lần lượt, không song song. Gặp 429 `TTS_BUDGET_EXHAUSTED` ⇒ dừng, in số câu còn thiếu. Gặp 204 ⇒ ghi chuỗi rỗng.
- Ghi bảng `src/content/journeySpeech.ts` (file sinh tự động, có dòng chú thích đầu file):

```ts
// FILE SINH TỰ ĐỘNG bởi scripts/gen-journey-tts.ts — chạy lại khi đổi câu Tấm kể.
export interface JourneyClip { url: string; text: string; hash: string }
/** Khoá: `${tour}/${stop}/${key}/${lang}` */
export const JOURNEY_SPEECH: Record<string, JourneyClip> = { /* ... */ };
```

- `hash` = sha1 của `text` (cắt 10 ký tự). Lần chạy sau: file mp3 tồn tại **và** hash khớp ⇒ bỏ qua; khác ⇒ sinh lại. Câu không còn trong JSON ⇒ xoá mp3 tương ứng.
- Tham số tuỳ chọn: `--tour north-spring` (chỉ một tour), `--dry-run` (chỉ in danh sách + tổng ký tự, không gọi API).
- Cách chạy (ghi ở đầu file, như `gen-static-tts.ts`), trong `frontend/`, PowerShell:

```powershell
$env:TTS_GEN_EMAIL="dev@vitale.vn"; $env:TTS_GEN_PASSWORD="<mật khẩu>"; npx --yes tsx scripts/gen-journey-tts.ts --dry-run
$env:TTS_GEN_EMAIL="dev@vitale.vn"; $env:TTS_GEN_PASSWORD="<mật khẩu>"; npx --yes tsx scripts/gen-journey-tts.ts
```

### 4.2 Phát trong hộp thoại Tấm kể

- Dùng `playSpeechUrl(id, url)` có sẵn trong `src/lib/tts.ts`. Không dùng `feedSpeech` (hàm đó cắt câu và gọi API).
- `id` = khoá trong `JOURNEY_SPEECH`. Không có file ⇒ không phát, vẫn hiện chữ.
- **Tắt tiếng Tấm** là cờ riêng `localStorage['vitale.journeyTamMuted']` (`'1'`/`'0'`). **Không** dùng `isVoiceMuted`/`setVoiceMuted` của chatbot: tắt ở đây không được tắt chatbot, và ngược lại.
- Tự phát `intro` khi vào trang: gọi một lần sau khi mount; trình duyệt chặn (autoplay) ⇒ bắt lỗi, đổi nút Nghe sang trạng thái nhấp nháy "Bấm để nghe". Không báo lỗi.
- Đổi giác quan ⇒ dừng câu đang đọc, phát câu mới (chỉ khi giác quan thật sự đổi, không phát lại mỗi lần cuộn).
- Đóng hộp thoại hoặc rời trang ⇒ dừng tiếng.

## 5. Kiểm tra trước khi báo xong

1. `npx --yes tsx scripts/gen-journey-tts.ts --dry-run` in đúng 12 câu/điểm và tổng ký tự.
2. Sau khi chạy thật: `public/audio/journey/north-spring/` có 48 file, mỗi file > 5 KB; chạy lại lần 2 thì **không gọi API lần nào** (tất cả bị bỏ qua).
3. `node node_modules/typescript/bin/tsc --noEmit -p .` sạch; `npm run lint` không lỗi mới.
4. Thêm test `src/lib/__tests__/journeySpeech.test.ts`: mọi tour published có đủ 12 khoá/điểm trong `JOURNEY_SPEECH`, mọi `url` trỏ tới file tồn tại trong `public/`.
5. Mở `/vi/journey/north-spring/van-mieu` (chưa đăng nhập): nghe lời mở đầu; cuộn qua 5 hành nghe đủ 5 câu; bấm Tắt tiếng Tấm ⇒ im, chatbot vẫn có giọng.
6. Chạy `scripts/verify.ps1`.

## 6. Quy tắc dự án (nhắc lại)

- Giữ nguyên kiểu xuống dòng của file đang sửa (CRLF).
- Không đụng link QR `/scan#t=`, `DOLL_TOKEN_HMAC_SECRET` hay định dạng token.
- Commit trên `main` với tác giả `AllainDev <blablovcl@gmail.com>`, **không push**.
- File `.ps1` chỉ dùng ký tự ASCII.
- Tự ghi lỗi của mình vào `docs/LESSONS.md` nếu có.
- Không chắc thì hỏi lại, đừng đoán.
