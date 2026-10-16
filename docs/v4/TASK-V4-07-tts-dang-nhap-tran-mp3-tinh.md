# TASK-V4-07 — Giọng đọc (TTS): phải đăng nhập, trần ký tự theo người + toàn hệ thống, câu cố định dùng MP3 làm sẵn

| Mục | Giá trị |
|---|---|
| Giai đoạn | 1 |
| Phụ thuộc | V4-05 (cùng đụng `lib/tts.ts`/màn chat), **chủ dự án đã chạy `docs/v4/sql/0.5-nap-cham-vang.sql`** (dữ liệu chấm vàng trên Neon) |
| Effort | M (2 commit: BE; FE + script + MP3) |
| Xử lý | S2 (Cao), P4 |
| Skill | `security-review`, `csharp-testing`, `react-testing` |

## 1. Mục tiêu (kiểm được) — quyết định F5–F8
1. `POST /api/v1/chat/tts` **chỉ** cho traveler đã đăng ký (`IsRegistered`); khách ⇒ `401 TTS_LOGIN_REQUIRED`.
2. Trần ký tự (đếm **sau** `SpeechText.ForSpeech`): `TTS_DAILY_CHARS_PER_USER` = 20000/người/ngày, `TTS_GLOBAL_DAILY_CHARS` = 300000/ngày toàn hệ thống (ngày theo giờ VN, như chat). Vượt ⇒ `429 TTS_BUDGET_EXHAUSTED` (không gọi MiniMax).
3. **Không** lưu file âm thanh của câu trả lời AI ở đâu cả.
4. 3 câu demo (EN+VI) và 2 câu trả lời chấm vàng nón/áo (EN+VI) phát từ **MP3 làm sẵn** trong `frontend/public/audio/tts/` ⇒ khách nghe được, không gọi API.
5. Người đăng nhập hết trần ⇒ chữ vẫn hiện đủ, dưới câu trả lời có **1 dòng nhỏ**: "Today's voice limit is used up — text still works. Voice resets tomorrow." / "Hôm nay đã hết lượt giọng đọc — chữ vẫn hiện đủ. Mai giọng đọc dùng lại được."

## 2. Hiện trạng (đã xác minh)
- `backend/WebApi/Controllers/ChatController.cs` `TextToSpeech` (~dòng 620–633): không `[Authorize]`, không kiểm traveler; `request.Text` dài > `SpeechText.MaxChars * 4` ⇒ 400; `SpeechText.ForSpeech(text)` rỗng ⇒ 204; `_tts.SynthesizeAsync(text)` ⇒ `File(audio, "audio/mpeg")`. Rate limit `/api/v1/chat/tts` 60/phút/IP (`Program.cs`).
- `SpeechText.MaxChars = 2500` (`backend/Application/Services/SpeechText.cs`).
- `MiniMaxTtsService`: MP3 64 kbps mono (≈ 0,57 KB/ký tự).
- Bảng `chat_daily_usage(traveler_id, day, questions, tokens)` khoá `(traveler_id, day)`, dòng `ChatDailyUsage.GlobalTravelerId = Guid.Empty` là tổng hệ thống; `ChatDailyUsageRepository.AddGlobalTokensAsync` dùng `INSERT … ON CONFLICT DO UPDATE`. Ngày VN: `ChatQuotaService.VnToday(utcNow)`.
- FE `frontend/src/lib/tts.ts`: `feedSpeech(id, text, done)` cắt câu bằng `sentenceCut(rest, done)` rồi `fetchTts(chunk)` (POST `/chat/tts`, `!res.ok` ⇒ `null` ⇒ câu đó im lặng, chữ hiện). `ChatContext` gọi `feedSpeech` cho **mọi** câu trả lời (kể cả demo `GuestDemo` → `sendMessage(question, answer)` và chấm vàng `sendQuickAccessory`).
- Câu demo: `frontend/src/content/demoChat.ts` (`DEMO_ANSWERS`, có thẻ `[SMILE]`/`[WAVE]`/`[POINT]` — `ForSpeech` phía server bỏ đi).
- Chấm vàng: `GET /api/v1/chat/accessory/{nonBaTam|aoTuThan}?language=vi|en` (SSE từng ký tự, công khai) — đọc từ bảng `hanoi_knowledge`.

## 3. Phạm vi file
**Commit 1 (BE)**: `backend/WebApi/Controllers/ChatController.cs`, `backend/Domain/Entities/ChatDailyUsage.cs`, `backend/Infrastructure/Persistence/ApplicationDbContext.cs`, `backend/Application/Interfaces/Repositories/IChatDailyUsageRepository.cs`, `backend/Infrastructure/Repositories/ChatDailyUsageRepository.cs`, migration mới `AddTtsChars`, `.env.example`, TẠO `backend/WebApi.IntegrationTests/TtsBudgetTests.cs`.
**Commit 2 (FE)**: `frontend/src/lib/tts.ts`, TẠO `frontend/src/lib/speechChunks.ts`, TẠO `frontend/src/content/staticSpeech.ts` (sinh tự động), TẠO `frontend/scripts/gen-static-tts.ts`, TẠO `frontend/public/audio/tts/*.mp3`, chỗ render câu trả lời ở `CompanionChatOverlay.tsx` (dòng nhỏ), `lib/locales/en.ts`, `vi.ts`, test FE. `docs/v4/PROGRESS.md`.

## 4. Các bước
### Commit 1 — Backend
1. Entity `ChatDailyUsage`: thêm `public int TtsChars { get; private set; }`; DbContext: `e.Property(x => x.TtsChars).HasColumnName("tts_chars").HasDefaultValue(0);`. Migration: `dotnet ef migrations add AddTtsChars --project Infrastructure --startup-project WebApi` (chỉ thêm 1 cột `integer not null default 0`; kiểm file migration không đụng bảng khác).
2. Repository thêm `Task<bool> TryAddTtsCharsAsync(Guid travelerId, DateOnly day, int chars, int cap, CancellationToken ct)`:
   ```sql
   INSERT INTO chat_daily_usage (traveler_id, day, questions, tokens, tts_chars)
   VALUES ({travelerId}, {day}, 0, 0, {chars})
   ON CONFLICT (traveler_id, day) DO UPDATE SET tts_chars = chat_daily_usage.tts_chars + EXCLUDED.tts_chars
   WHERE chat_daily_usage.tts_chars + EXCLUDED.tts_chars <= {cap}
   RETURNING tts_chars
   ```
   Có dòng trả về ⇒ `true`. Thêm `Task SubtractTtsCharsAsync(Guid travelerId, DateOnly day, int chars, CancellationToken ct)` (`UPDATE … SET tts_chars = GREATEST(0, tts_chars - {chars})`). (Kiểm trước: `chat_daily_usage.traveler_id` có FK tới `travelers` không — có thì dòng người dùng hợp lệ vì traveler đã đăng ký tồn tại; dòng tổng `Guid.Empty` đã được code hiện tại chèn nên không có FK chặn. Khác ⇒ DỪNG hỏi.)
3. `TextToSpeech` theo đúng thứ tự:
   1. Kiểm độ dài như cũ ⇒ `text = SpeechText.ForSpeech(...)` ⇒ rỗng ⇒ 204 (như cũ, không trừ).
   2. `var traveler = TryGetTraveler();` không có hoặc `!traveler.IsRegistered` ⇒ `throw new AppException("TTS_LOGIN_REQUIRED", 401, "Sign in to hear Nàng Tấm.")`.
   3. `day = ChatQuotaService.VnToday(DateTime.UtcNow).Day`; `n = text.Length`.
   4. `TryAddTtsCharsAsync(traveler.Id, day, n, perUserCap)` false ⇒ `429 TTS_BUDGET_EXHAUSTED` (`details: { scope: "user", resetAt }`).
   5. `TryAddTtsCharsAsync(ChatDailyUsage.GlobalTravelerId, day, n, globalCap)` false ⇒ `SubtractTtsCharsAsync(traveler.Id, day, n)` ⇒ `429 TTS_BUDGET_EXHAUSTED` (`scope: "global"`).
   6. `SynthesizeAsync` như cũ. Lỗi provider ⇒ để `ExceptionHandlingMiddleware` xử lý như cũ (không hoàn ký tự — đơn giản; ghi chú `ponytail:` trong code).
   `resetAt` = mốc `VnToday(...).ResetAtUtc`. Trần đọc từ cấu hình `TTS_DAILY_CHARS_PER_USER` (mặc định 20000), `TTS_GLOBAL_DAILY_CHARS` (mặc định 300000).
4. `.env.example`: thêm 2 biến kèm chú thích.

### Commit 2 — Frontend + MP3
5. **Cắt câu không phụ thuộc tốc độ chữ đến** (bắt buộc, nếu không bảng MP3 tĩnh sẽ trượt):
   - Hiện tại `sentenceCut(rest, done)` khi `done = true` trả **cả phần còn lại**. Lần cập nhật chữ cuối rơi đúng lúc `isStreaming` thành `false` (React gộp render — xảy ra với SSE chấm vàng khi nhiều ký tự về trong 1 lần đọc mạng, và với người bật "giảm chuyển động" vì `typingSpeedMs` = 0 ⇒ cả câu hiện 1 lần) ⇒ nhiều câu bị gộp thành 1 đoạn ⇒ không khớp bảng.
   - TẠO `frontend/src/lib/speechChunks.ts` (**không import gì**, để script Node dùng được): chuyển `MIN_CHUNK`, `BOUNDARY`, `sentenceCut` từ `tts.ts` sang, sửa thân hàm: luôn tìm ranh giới như khi chưa xong, `done` chỉ quyết định phần đuôi — `return cut || (done ? rest.length : 0);` (bỏ dòng `if (done) return rest.length;`). Thêm `export function speechChunks(fullText: string): string[]` = lặp `sentenceCut(rest, true)` trên toàn văn bản, mỗi đoạn `trim`, bỏ rỗng.
   - `tts.ts` import `sentenceCut` từ file mới (giữ `export { sentenceCut }` lại nếu test cũ import từ `tts`). Vòng `while` của `feedSpeech` giữ nguyên.
   - Hệ quả (chấp nhận): đoạn cuối nhiều câu giờ được tách nhỏ ⇒ tải song song như các đoạn giữa.
6. **`fetchTts(text)`**:
   - Tra `STATIC_SPEECH[text]` (từ `content/staticSpeech.ts`) trước ⇒ có ⇒ trả đường dẫn tĩnh (không fetch API, không `createObjectURL`). `stopSpeech` chỉ `URL.revokeObjectURL` với chuỗi bắt đầu bằng `blob:`.
   - Biến module `voiceBudget: { hitId: string; until: number } | null`. Khi còn hiệu lực (`Date.now() < until`) ⇒ `fetchTts` **không gọi API** (trả `null`), chỉ dùng MP3 tĩnh.
   - API trả `429` + `errorCode === "TTS_BUDGET_EXHAUSTED"` ⇒ nếu `voiceBudget` trống/hết hạn: `voiceBudget = { hitId: <id câu trả lời đang đọc>, until: Date.parse(details.resetAt) || Date.now() + 3_600_000 }` + `notify()`. (`fetchTts` cần biết id ⇒ thêm tham số `id`.)
   - Export `isVoiceBudgetExhausted(id: string): boolean` = `voiceBudget?.hitId === id`. Ghi chú: biến mất khi tải lại trang (lần sau gọi API sẽ nhận 429 và hiện lại 1 lần — chấp nhận).
   - `401 TTS_LOGIN_REQUIRED` ⇒ trả `null` như lỗi khác (khách vốn không gọi API cho câu tĩnh).
7. `CompanionChatOverlay` (chỗ hiện câu trả lời của Nàng Tấm; đăng ký `subscribeSpeech` nếu chỗ đó chưa nghe): `isVoiceBudgetExhausted(message.id)` ⇒ dòng nhỏ mục 1.5 dưới bong bóng (chữ nhỏ, màu phụ sẵn có, `role="status"`), khoá locale `t.chat.voiceLimit` trong `lib/locales/en.ts` + `vi.ts` (mục `chat`).
8. Script `frontend/scripts/gen-static-tts.ts` (chạy bằng `npx --yes tsx scripts/gen-static-tts.ts`, KHÔNG thêm vào `package.json`):
   - Đọc biến môi trường `TTS_GEN_API` (mặc định `https://api.vitale.com.vn/api/v1`), `TTS_GEN_EMAIL`, `TTS_GEN_PASSWORD` (tài khoản `dev@vitale.vn` trên production — chủ dự án nhập khi chạy, không ghi vào file).
   - Đăng nhập `POST {api}/auth/login` ⇒ giữ cookie `vitale_jwt`.
   - Import **chỉ** `../src/lib/speechChunks` và `../src/content/demoChat` (2 file không có import khác).
   - Văn bản: `DEMO_ANSWERS[i].en/.vi` và 4 câu chấm vàng lấy bằng `GET {api}/chat/accessory/{nonBaTam|aoTuThan}?language={vi|en}` (ghép các sự kiện SSE `content`; 404 ⇒ dừng báo "chưa nạp dữ liệu chấm vàng").
   - Với mỗi văn bản ⇒ `speechChunks(text)` ⇒ mỗi chunk `POST {api}/chat/tts` `{ text: chunk }` (cookie) ⇒ 204 ⇒ bỏ qua; 200 ⇒ lưu `public/audio/tts/{demo-1-en|acc-nonBaTam-vi|…}-{số thứ tự 2 chữ số}.mp3`.
   - Sinh `src/content/staticSpeech.ts`: `export const STATIC_SPEECH: Record<string, string> = { "<chunk>": "/audio/tts/<tên>.mp3", … }` (JSON.stringify khoá, sắp theo tên file) + chú thích "FILE SINH TỰ ĐỘNG — chạy lại script khi đổi câu demo, nội dung chấm vàng hoặc giọng".
   - Tổng ký tự ~5.300 < trần 20.000 của 1 tài khoản/ngày.
9. Chạy script (cần mạng tới production + mật khẩu dev): **agent không có mật khẩu production ⇒ dừng, đưa lệnh cho chủ dự án chạy**, nhận lại file MP3 + `staticSpeech.ts` rồi commit.

## 5. Test
- BE `TtsBudgetTests.cs` (thay `ITextToSpeechService` bằng bản giả trả 3 byte, đếm số lần gọi): khách (không JWT) ⇒ 401 `TTS_LOGIN_REQUIRED`, giả **không** bị gọi; đăng nhập ⇒ 200; đặt `TTS_DAILY_CHARS_PER_USER=100` (qua `WithWebHostBuilder` + `UseSetting`) ⇒ gửi 60 ký tự 2 lần ⇒ lần 2 `429` `scope=user`; `TTS_GLOBAL_DAILY_CHARS=100` ⇒ lần vượt ⇒ 429 `scope=global` và `tts_chars` của người **không** tăng; 10 request song song 20 ký tự với trần 100 ⇒ đúng 5 thành công; văn bản chỉ có `[SMILE]` ⇒ 204, không trừ.
- FE Jest: với mỗi `DEMO_ANSWERS` (EN, VI), các đoạn `feedSpeech` gửi (mock `fetch` ghi lại body, `STATIC_SPEECH` mock rỗng, `setSpeechEnabled(true)` trước) **giống hệt** `speechChunks(text)` trong 3 cách đưa chữ: từng ký tự rồi 1 lần `done`; từng khối 3 ký tự với lần cuối `done = true` cùng lúc; cả văn bản 1 lần `done = true`; **mọi** chunk của 6 câu demo có trong `STATIC_SPEECH` (test này chạy sau khi có file sinh); `fetchTts` với chunk có trong bảng ⇒ không gọi `fetch`; 429 `TTS_BUDGET_EXHAUSTED` ⇒ `isVoiceBudgetExhausted` = true.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~TtsBudget"` | PASS |
| `npm test -- tts staticSpeech` | PASS |
| `scripts/verify.ps1` | PASS |
| Sau deploy: `curl -s -o /dev/null -w "%{http_code}" -X POST https://api.vitale.com.vn/api/v1/chat/tts -H "Content-Type: application/json" -d '{"text":"Xin chào"}'` | `401` |
| Tay: khách bấm 3 chip demo + chạm 2 chấm vàng | Có giọng; tab Network không có `/chat/tts` |

## 7. Việc chủ dự án làm tay
1. Trước task: chạy `docs/v4/sql/0.5-nap-cham-vang.sql` trên Neon (nếu chưa).
2. Deploy theo thứ tự **FE trước** (MP3 + bảng tĩnh) ⇒ migration `AddTtsChars` (nhánh Neon sao lưu trước) ⇒ BE. Đặt 2 biến `TTS_DAILY_CHARS_PER_USER=20000`, `TTS_GLOBAL_DAILY_CHARS=300000` trên Cloud Run.
3. Chạy script bước 8 khi agent đưa lệnh: trong `frontend`, PowerShell: `$env:TTS_GEN_EMAIL="dev@vitale.vn"; $env:TTS_GEN_PASSWORD="<mật khẩu>"; npx --yes tsx scripts/gen-static-tts.ts`.

## 8. Commit
1. `fix(security): V4-07 TTS bắt đăng nhập + trần ký tự theo người và toàn hệ thống`
2. `feat(chat): V4-07 câu demo và chấm vàng phát MP3 làm sẵn, báo hết lượt giọng đọc`
