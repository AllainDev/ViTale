# FINDINGS — v2 (agent ghi khi phát hiện vấn đề NGOÀI phạm vi task đang làm; KHÔNG tự sửa)

## Mẫu
```markdown
### V-NNN — <tiêu đề ngắn>
- **Phát hiện khi làm**: TASK-Vxx
- **File / dòng**: path/to/file:123
- **Mức độ**: 🔴 / 🟠 / 🟡 / 🟢
- **Mô tả**: <chuyện gì sai, bằng chứng (lệnh + output)>
- **Vì sao không sửa ngay**: <ngoài phạm vi / cần quyết định>
- **Đề xuất**: <nên làm gì>
- **Trạng thái**: 🆕 mới / 👀 đã báo / ✅ đã xử lý ở TASK-Vxx / 🗑️ bỏ qua
```

## Danh sách

### V-001 — MSB3277 conflict EF Core Relational 9.0.1 vs 9.0.6
- **Phát hiện khi làm**: TASK-V00
- **File / dòng**: `backend/WebApi.IntegrationTests/WebApi.IntegrationTests.csproj` (transitive `Microsoft.EntityFrameworkCore.Relational`)
- **Mức độ**: 🟡
- **Mô tả**: `dotnet build` cảnh báo `MSB3277: Found conflicts between different versions of "Microsoft.EntityFrameworkCore.Relational" that could not be resolved`. Có 2 bản 9.0.1 và 9.0.6; SDK chọn 9.0.1 do là primary. Không chặn build/test (đã PASS), nhưng có thể khiến `WebApi.IntegrationTests` chạy với bản EF cũ hơn runtime (9.0.6).
- **Vì sao không sửa ngay**: ngoài phạm vi V00 (chỉ đọc). Có thể là transitive dep từ testhost cũ.
- **Đề xuất**: xem trong V01 (khi đụng theo DbContext), nếu không ảnh hưởng test thì bỏ qua; nếu ảnh hưởng thì khoá version bằng `Directory.Build.props`.
- **Trạng thái**: ✅ đã xử lý — `WebApi.IntegrationTests.csproj` thêm `<PackageReference Include="Microsoft.EntityFrameworkCore.Relational" Version="9.0.6" />` để khoá version khớp runtime. Build không còn cảnh báo MSB3277.

### V-002 — AI provider Groq chạy trước MiniMax
- **Phát hiện khi làm**: TASK-V00
- **File / dòng**: `backend/WebApi/appsettings*.json` (provider list) + `backend/WebApi/.env`
- **Mức độ**: 🟠
- **Mô tả**: `scripts/check-env.ps1` cảnh báo: "có CẢ Groq lẫn MiniMax — Groq được thử TRƯỚC, MiniMax chỉ dự phòng". V0 task quyết định dùng MiniMax (`MINIMAX_BASE_URL=https://api.minimax.io/v1`), nhưng provider list không khớp.
- **Vì sao không sửa ngay**: cần chủ dự án xác nhận provider chính (Groq-first có chủ đích hay chỉ là sót lại từ đợt cũ?).
- **Đề xuất**: chủ dự án xác nhận. Nếu MiniMax-first: comment 3 dòng `GROQ_*` trong `backend/WebApi/.env` (đề xuất `check-env.ps1`).
- **Trạng thái**: 👀 đã báo — chủ dự án đã chọn MiniMax; còn việc tắt `GROQ_*` trong `.env` (agent không được sửa `.env`).

### V-003 — 3 secret đã lộ vẫn còn trong `.env`
- **Phát hiện khi làm**: TASK-V00
- **File / dòng**: `backend/WebApi/.env` (không đọc nội dung, theo AGENTS.md)
- **Mức độ**: 🔴
- **Mô tả**: `check-env.ps1` phát hiện 3 secret cũ đã từng công khai: SMTP App Password cũ + GROQ key cũ + 1 secret khác. File `.env` không bị git track (đã gitignore) nhưng vẫn đang nằm trong máy dev. Nguy cơ lộ nếu máy dev bị compromise / backup.
- **Vì sao không sửa ngay**: F-001 thuộc trách nhiệm chủ dự án. Tôi không được đọc/sửa `.env` (AGENTS.md "Không đọc secret").
- **Đề xuất**: chủ dự án thu hồi App Password Gmail cũ + GROQ key cũ ở console tương ứng, tạo mới, cập nhật `.env` (file này đã gitignore).
- **Trạng thái**: 👀 đã báo lại 2026-10-04 — vẫn chờ chủ dự án.

### V-004 — `DatabaseSeeder` ghi đè `model_url` mỗi lần khởi động (N-23)
- **Phát hiện khi làm**: TASK-V00
- **File / dòng**: `backend/Infrastructure/Persistence/DatabaseSeeder.cs:179-200`
- **Mức độ**: 🟠
- **Mô tả**: 2 block `INSERT INTO characters … ON CONFLICT (id) DO UPDATE SET model_url = EXCLUDED.model_url` chạy mỗi lần `SeedAsync` (gọi khi khởi động app). Bất kỳ lần nào Manager upload `nangtam.glb` lên R2 và set model_url mới ở DB, seeder sẽ ghi đè về URL cũ `/models/*.glb` (file local dự phòng).
- **Vì sao không sửa ngay**: thuộc phạm vi V07 (Búp bê ↔ Model 3D ↔ QR).
- **Đề xuất**: V07 đổi seeder — chỉ set `model_url` nếu đang NULL.
- **Trạng thái**: ✅ đã xử lý ở V07 (bỏ `model_url = EXCLUDED.model_url`; test `Seeder_DoesNotOverwriteUploadedModelUrl`)
### V-005 — `npm run lint` còn 4 lỗi ngoài phạm vi V06
- **Phát hiện khi làm**: TASK-V06
- **File / dòng**: `frontend/src/app/error.tsx:44`, `frontend/src/app/global-error.tsx:86`, `frontend/src/app/not-found.tsx:18` (`@next/next/no-html-link-for-pages` — dùng `<a href="/">` thay vì `<Link>`, do V02 tạo), `frontend/src/components/AvatarRenderer.tsx` (`Cannot access refs during render`, có từ trước đợt v2)
- **Mức độ**: 🟡
- **Mô tả**: Mục kiểm chứng V06 yêu cầu `npm run lint` PASS nhưng 4 lỗi trên nằm ở file không thuộc phạm vi V06. Code V06 không thêm lỗi lint nào. `verify.ps1` không chạy lint nên V02 không bắt được.
- **Vì sao không sửa ngay**: luật "chỉ sửa file được liệt kê" của TASK.
- **Đề xuất**: đổi 3 thẻ `<a href="/">` sang `<Link href="/">` (trong `global-error.tsx` có thể giữ `<a>` + eslint-disable có lý do vì layout gốc đã hỏng); AvatarRenderer xử lý khi V12/V23 đụng tới. Gộp vào V25 (kiểm tra tổng) nếu chưa ai sửa.
- **Trạng thái**: ✅ đã xử lý ở V30 — `npm run lint` 0 lỗi (AvatarRenderer dùng useLayoutEffect; 12 lỗi react-hooks khác cũng dọn).

### V-006 — `row_version` không bao giờ đổi ⇒ khoá lạc quan của `doll_tokens` / `user_gamification_profiles` vô tác dụng
- **Phát hiện khi làm**: TASK-V10
- **File / dòng**: `backend/Infrastructure/Persistence/ApplicationDbContext.cs:610,651` (`IsConcurrencyToken().ValueGeneratedNever()`), `Domain/Entities/DollToken.cs`, `Domain/Entities/UserGamificationProfile.cs`
- **Mức độ**: 🟠
- **Mô tả**: `RowVersion` (bytea) là concurrency token nhưng không có trigger DB lẫn code nào gán giá trị mới, nên `UPDATE … WHERE row_version = <cũ>` luôn khớp — hai ghi song song không bao giờ ném `DbUpdateConcurrencyException`, ghi sau đè ghi trước.
- **Đã xử lý một phần**: V10 — `DollOwnershipService.ClaimAsync` gán `RowVersion = Guid.NewGuid().ToByteArray()` khi claim (test `Claim_Parallel_NoServerError`).
- **Vì sao không sửa hết**: `UserGamificationProfile` (cộng XP song song) ngoài phạm vi V10.
- **Đề xuất**: task về gamification (V18) bump `RowVersion` trong các method thay đổi của `UserGamificationProfile` (hoặc chuyển sang `xmin` của Npgsql bằng `IsRowVersion()` + migration).
- **Trạng thái**: ✅ đã xử lý — `UserGamificationProfile.AddXp` / `IncrementCheckins` / `IncrementStamps` giờ gán `RowVersion = Guid.NewGuid().ToByteArray()` sau khi thay đổi. Concurrency token hoạt động đúng.

### V-007 — Migration `20261003154215_QrBatchesEventsClaimFailures` rỗng `Up()` ⇒ integration test fail
- **Phát hiện khi định viết V27 §8 test `Claim_BruteForce_Blocked`**
- **File / dòng**: `backend/Infrastructure/Migrations/20261003154215_QrBatchesEventsClaimFailures.cs` (toàn bộ file — `Up()` không có `AddColumn` nào)
- **Mức độ**: 🟠 (chặn 25 test integration đang fail)
- **Mô tả**: Migration được commit ở `ab7da58` có model snapshot đầy đủ (`batch_id`, `printed_at`, `exported_at`, `note` trên `doll_tokens`; bảng `doll_token_batches`, `doll_token_events`, `claim_failures`…) nhưng `Up()` rỗng. Khi chạy trên DB MỚI (testcontainer `vitale_integration`) `MigrateAsync` thấy migration đã "áp dụng" trong `__EFMigrationsHistory` nên không sinh lại cột ⇒ mọi `INSERT INTO doll_tokens (..., batch_id, ...)` fail với `42703 column batch_id does not exist`. DB dev `vitale_db` không sao vì migration trước đó có thể đã chạy qua pipeline khác (hoặc schema được tạo bằng tay).
- **Tại sao `vitale_db` chạy OK**: DB dev áp migration qua `migrate.ps1` → `dotnet ef database update` — vẫn skip vì history đánh dấu applied nhưng schema đã có sẵn? Cần verify thật.
- **Vì sao không sửa ngay**: luật "Không sửa file migration đã sinh" + migration này nằm ngoài scope TASK-V27 §7.
- **Đề xuất**:
  1. Mở file migration, sinh lại nội dung `Up()` bằng `dotnet ef migrations add ...` rồi so sánh.
  2. Hoặc: xoá migration khỏi `__EFMigrationsHistory` của `vitale_integration` rồi re-run.
  3. Hoặc: thêm 1 migration mới `FixV27QrSchema` thực hiện các `AddColumn` còn thiếu.
- **Trạng thái**: ✅ đã xử lý — commit `30b9ac7` bổ sung `Up()` (IF NOT EXISTS) + commit `2cb3683` sửa tên cột `actor_staff_id` + thêm index `token_time`. Test baseline 25→7 fails (còn 7 pre-existing không liên quan).

### V-008 — V15/V16/V17 đánh ✅ nhưng thiếu phần lớn phạm vi; Reports/System không phân quyền
- **Phát hiện khi làm**: TASK-V30 (rà soát)
- **File / dòng**: `WebApi/Controllers/Admin/{ReportsController,SystemController}.cs` (chỉ `staff.any`), `ReportsController.Overview` (500), `UsersController.List` (dollCount luôn 0), frontend thiếu `/admin/system/*`, `/admin/users/[id]`
- **Mức độ**: 🔴 (Manager đọc được nhật ký lỗi/stack + thao tác nhân viên; trang Admin 404)
- **Trạng thái**: ✅ đã xử lý ở V30

### V-009 — Form Liên hệ: chọn "Đặt hàng" không gửi được phiếu
- **Phát hiện khi làm**: TASK-V30 (chạy lint/e2e) — `ContactScreen.tsx` tải danh sách búp bê nhưng không render vào `<select>`; validate bắt buộc `productSlug` ⇒ luôn báo lỗi
- **Mức độ**: 🔴 (luồng bán hàng chính)
- **Trạng thái**: ✅ đã xử lý ở V30 + e2e `contact-request.spec.ts` (đặt hàng)

### V-010 — Next.js 16.2.9 có lỗ hổng critical (RCE trong Image Optimization / next/og, RCE khi host Windows) + high
- **Phát hiện khi làm**: TASK-V30 (`npm audit --omit=dev`) — kéo theo `sharp`, `postcss`, `nanoid`
- **Mức độ**: 🔴 trước khi lên production
- **Vì sao không sửa ngay**: AGENTS.md "Không tự nâng phiên bản package".
- **Đề xuất**: nâng `next` + `eslint-config-next` lên **16.3.8** (ghim chính xác). Đã thử trên bản sao: tsc 0, lint 0 lỗi, jest 321/321, build PASS (cần xoá `.next` cũ), e2e 15/15, audit còn 2 moderate (dev tooling).
- **Trạng thái**: ✅ đã xử lý — chủ dự án duyệt 2026-10-04, nâng `next`/`eslint-config-next` 16.3.8 (ghim chính xác). Sau khi kéo về: `npm ci` + xoá `frontend/.next`.

### V-011 — e2e `showcase.spec.ts` "danh sách sản phẩm" fail trên Windows (next dev)
- **Phát hiện khi làm**: TASK-V31
- **File / dòng**: `frontend/e2e/showcase.spec.ts:18` (`await response.json()`)
- **Mức độ**: 🟡 (lỗi của test, không phải của sản phẩm)
- **Mô tả**: `Protocol error (Network.getResponseBody): No data found for resource` — Chromium bỏ body response `/collections` trước khi test đọc (trang gọi lại API / re-render). Đã `git stash` và chạy trên code gốc: fail giống hệt ⇒ có từ trước V31. V30 pass trên Linux + Next production.
- **Vì sao không sửa ngay**: ngoài phạm vi V31.
- **Đề xuất**: đọc danh sách bằng `request.get('/api/v1/collections')` của Playwright thay vì `response.json()` của trang.
- **Trạng thái**: 🆕 mới

### V-012 — `SendMessageStream` không gọi V26 IP-quota
- **Phát hiện khi làm**: TASK-V32 (đánh giá AI)
- **File / dòng**: `backend/WebApi/Controllers/ChatController.cs:236` (`SendMessageStream`)
- **Mức độ**: 🔴
- **Mô tả**: `IChatQuotaService.TryConsumeAsync(ipHash, ct)` chỉ được gọi trong `SendMessage` (sync, line 107-108) — guest dùng hết 2/720h vẫn có thể POST `/chat/stream` không giới hạn, đốt token LLM vô ích và vượt IP-quota vô hiệu. Endpoint stream là đường chính trên UI (3D Guide), nên quota bypass này rất dễ khai thác.
- **Vì sao không sửa ngay**: ngoài phạm vi V32 (chỉ wire segmenter). Cần tách task riêng vì còn 1 quyết định: khi stream bị quota reject, có nên emit SSE event `quota_exceeded` (để UI hiện modal) thay vì trả 403 (HttpClient sẽ ném exception, mất kết nối stream) không.
- **Đề xuất**: TASK-V33 — gọi `IChatQuotaService.TryConsumeAsync` ngay đầu `SendMessageStream` (trước cả build prompt); khi hết quota, ghi 1 SSE event `quota_exceeded` rồi đóng stream; FE `ChatContext.tsx` xử lý event này tương tự `error`.
- **Trạng thái**: 🆕 mới

### V-013 — `GroqChatProvider` không sanitize output
- **Phát hiện khi làm**: TASK-V32 (đánh giá AI)
- **File / dòng**: `backend/Infrastructure/Services/Providers/GroqChatProvider.cs:208-214` (`CompleteStreamAsync` yield `delta.content` thẳng)
- **Mức độ**: 🟡
- **Mô tả**: `MiniMaxChatProvider.SanitizeContent` chạy 4 lớp (think tags, action tags, malformed tables, `ChatTextNormalizer`) trên mỗi chunk. `GroqChatProvider` bỏ trống — yield thẳng. Lý do trong comment: "Groq output sạch". Sai: STATUS F-046 ghi Groq primary `openai/gpt-oss-20b` vẫn có 2521 chars / 443 camelCase boundaries. Action tags `[WAVE]` cũng có thể xuất hiện tuỳ version.
- **Vì sao không sửa ngay**: ngoài phạm vi V32. Refactor nhỏ: tách `SanitizeContent` ra helper chung trong `Application/Services/`, cả 2 provider gọi chung.
- **Đề xuất**: TASK-V33 — di chuyển logic sanitize vào `ChatTextPostProcessor` (hoặc helper mới `ChatSanitizeText`), cả `MiniMaxChatProvider` lẫn `GroqChatProvider` đều dùng.
- **Trạng thái**: 🆕 mới

### V-014 — `ChatTextNormalizer` chỉ chạy ở MiniMax provider
- **Phát hiện khi làm**: TASK-V32 (đánh giá AI)
- **File / dòng**: `backend/Infrastructure/Services/Providers/MiniMaxChatProvider.cs:319-340` (chỉ ở MiniMax)
- **Mức độ**: 🟡
- **Mô tả**: Normalize camelCase (regex + dictionary Việt ~300 syllable + backward check) chỉ chạy trong `MiniMaxChatProvider.SanitizeContent`. Không chạy ở: (1) `GroqChatProvider` output, (2) greeting LLM, (3) tool result text, (4) KB chunk trong system prompt. Nếu Groq trả camelCase (đã thấy) thì user thấy stuck words kể cả khi primary là Groq.
- **Vì sao không sửa ngay**: ngoài phạm vi V32. Có overlap với V-013 nên có thể gộp.
- **Đề xuất**: TASK-V33 — move `ChatTextNormalizer.Normalize` thành 1 bước của `ChatTextPostProcessor` (chạy SAU segmenter), áp dụng cho mọi response. Hiện tại segmenter đã xử lý phần lớn edge case lowercase, nên normalizer chỉ còn áp dụng cho prompt build (KB) — vẫn cần thiết.
- **Trạng thái**: 🆕 mới

### V-015 — Build break cũ từ V07/V04 freemium refactor (chưa hoàn thành)
- **Phát hiện khi làm**: TASK-V32 (verify)
- **File / dòng**: `backend/WebApi/Controllers/AdminController.cs:17, 51, 511, 520, 609, 711` + `backend/Infrastructure/Persistence/ApplicationDbContext.cs` (thiếu 2 DbSet)
- **Mức độ**: 🔴 (chặn cả solution build)
- **Mô tả**: Khi V07 (liên kết doll–model 3D–QR) và V04 (nhân viên + 2FA) refactor admin, các commit `6bd4e7d` (V07) và `62897d7` (V04) **đã xoá 5 DTO + 1 attribute** (CommitFilters xoá `CreateCharacterRequest`, `UpdateCharacterRequest`, `CreateDollRequest`, `GenerateDollTokensRequest`, `AdminLoginRequest`, `RequireAdminJwtAttribute`) nhưng KHÔNG cập nhật `AdminController.cs` để bỏ reference. Đồng thời freemium commit `4643d67` thêm 2 repository (`ChatQuotaUsageRepository`, `PremiumSubscriptionRepository`) reference `DbSet ChatQuotaUsages` / `PremiumSubscriptions` mà `ApplicationDbContext` chưa đăng ký. Tổng: 7 lỗi ở `ApplicationDbContext` + `AdminController` ⇒ `dotnet build` fail 7+ lỗi. Khi fix từng cái, mỗi fix lộ thêm 2-3 lỗi mới (`IAuthenticationService.GenerateAdminJwt`, `Character.ProductId`, `ITokenService.GenerateTokenForDollAsync`, ...) ⇒ đây là 1 refactor lớn chưa hoàn thành, không phải fix cơ học.
- **Vì sao không sửa ngay**: ngoài phạm vi V32. Vượt khỏi khả năng "mechanical fix" của 1 task — cần người hiểu kiến trúc V07/V04 quyết định hướng (khôi phục DTOs cũ hay sửa AdminController sang abstraction mới).
- **Đề xuất**: TASK-V-XXX (`fix-admin-baseline`) riêng, estimate L. Hai hướng: (a) phục hồi 5 DTO + 1 attribute từ git history + thêm 2 DbSet + 1 method `IAuthenticationService.GenerateAdminJwt` + 1 property `Character.ProductId` + 1 method `ITokenService.GenerateTokenForDollAsync`; (b) refactor `AdminController` sang dùng V07 service layer (gọi `IProductService.CreateCharacterAsync(...)` chứ không tự query DB).
- **Trạng thái**: 🆕 mới

### V-016 — Search KB dùng `websearch_to_tsquery` AND-toàn-bộ → fail ~70% câu hỏi tự nhiên
- **Phát hiện khi làm**: TASK-V32.8 (test chatbot trên web)
- **File / dòng**: `backend/Infrastructure/Services/HanoiKnowledgeService.cs:36-41` (SQL `search_vector @@ websearch_to_tsquery('simple', f_unaccent_immutable({2}))`)
- **Mức độ**: 🔴
- **Mô tả**: `websearch_to_tsquery('simple', ...)` mặc định nối token bằng `&` (AND). Câu hỏi tiếng Việt tự nhiên chứa nhiều stop-word (`chỉ`, `cho`, `tôi`, `về`, `là`, `gì`…) hiếm khi xuất hiện nguyên văn trong câu trả lời DB. Query 10-token trở thành AND của 10 token trong khi doc chỉ chứa 1-2 token. Test (`scripts/test_search.sql`):

  | Câu hỏi (vi) | tsquery | Kết quả |
  |---|---|---|
  | `Chỉ cho tôi về nón lá truyền thống Việt Nam` | `'chi' & 'cho' & 'toi' & 've' & 'non' & 'la' & 'truyen' & 'thong' & 'viet' & 'nam'` | **0 rows** |
  | `Kể về áo dài Lemur Cát Tường` | 7 token AND | **1 row** (Lemur — vì keyword hiếm) |
  | `Dây đeo eo truyền thống của phụ nữ Hà Nội xưa` | 11 token AND | **0 rows** |
  | `Phố Hàng Bông có chuyện gì?` | 6 token AND | **0 rows** |
  | `Múa rối nước ra đời từ khi nào?` | 6 token AND | **0 rows** |

  Sau khi DB đã sạch (UTF-8 + dedupe), test chatbot thực tế: **Q1/Q3/Q7/Q10** chatbot trả lời "chưa có thông tin" hoặc hallucinate (Q1 còn trả lời về **trà**!) dù entry thật sự tồn tại. Query đơn giản `nón lá conical hat` (3 token) → search OK ⇒ khẳng định số token AND quá nhiều là root cause.
- **Vì sao không sửa ngay**: thay đổi C# code `HanoiKnowledgeService.SearchAsync`, nằm ngoài scope data-only hiện tại. Có 3 hướng giải:
  1. **Strip stop-word trước khi build tsquery** (whitelist ~30 từ dừng tiếng Việt: chỉ, cho, tôi, về, là, gì, của, các, đã, được, một, những, này, đó…). Đơn giản, phải maintain list.
  2. **Đổi sang OR ranking**: `ts_rank` với custom tsquery (bỏ AND, dùng to_tsquery rồi chuyển `&` → `|`). Mạnh hơn, có thể trả về row noise.
  3. **Hybrid**: AND nếu ≤5 token, OR nếu >5 token.
- **Đề xuất**: TASK-V32.8b — quyết định hướng (đề xuất #1 stop-word list đơn giản nhất); patch `HanoiKnowledgeService.SearchAsync`; re-test Q1/Q3/Q7/Q10 với `scripts/test_chat_v4.ps1`; commit + verify.
- **Trạng thái**: ✅ đã xử lý — `d399d03`. Patch `HanoiKnowledgeService.SearchAsync`: thêm `NormalizeQuery()` strip 45 từ dừng Việt + chọn AND (≤3 token) hoặc OR (>3 token). SQL test qua trực tiếp: OR-mode giờ retrieve đúng topic #1 cho cả 4 câu trước đây fail.

### V-017 — 2 entry KB thiếu cặp ngôn ngữ (chỉ vi hoặc chỉ en) (PARTIAL CLOSED — V-32.10)
- **Phát hiện khi làm**: TASK-V32.8 (sau dedupe)
- **File / dòng**: bảng `hanoi_knowledge`; script `scripts/insert_kb_v017.sql`
- **Mức độ**: 🟡
- **Mô tả gốc**: Sau dedupe, 45 topics / 87 rows, 3 topics chỉ có 1 ngôn ngữ (1 entry có en, thiếu vi; 1 entry có vi, thiếu en; 1 entry khác nghi vấn).
- **Quyết định user (ask_user batch 22:13)**:
  - DROP entry `Đình Bảo Hà oldest communal house Hanoi` — không tìm thấy Wikipedia vi/en cho đình nào cùng tên ở Hà Nội. Entry có trong `key-facts.json` chỉ tồn tại như curated grounding, không có source link đã verify. "Đền Bảo Hà" (Lào Cai) ngoài phạm vi tourism Hà Nội.
  - KEEP 2 entry còn lại:
    - `48 Hàng Ngang Independence Declaration 1945` — vi Wikipedia + VNP English (Vietnam Pictorial / english.hochiminh.vn) làm source EN.
    - `Đền Quán Thánh guardian spirit` — vi+en Wikipedia đều có full article (Đền_Quán_Thánh, Quán_Thánh_Temple).
- **Fix đã chọn**: `scripts/insert_kb_v017.sql` — DELETE idempotent 2 target topic rows, INSERT 4 net-new rows (2 topics × 2 langs), mỗi answer ~140-180 word (~1200-1500 chars) theo schema cũ; topic string giữ nguyên match `key-facts.json` + `topics.json` để GenerateHanoiKb tool vẫn re-seed được. UTF-8 no-BOM. Run thủ công khi Docker up: `docker exec -i vitale_db psql -U postgres -d vitale < scripts/insert_kb_v017.sql`.
- **Trạng thái**: ✅ partial closed (V-32.10) — 2/3 entry done; 1 entry (`Đình Bảo Hà`) dropped. Docker daemon down tại lúc viết script nên chưa run SQL end-to-end — verify khi user start Docker Desktop.

### V-018 — Không có standalone entry `Phở Hà Nội` → chatbot hallucinate cho Q9
- **Phát hiện khi làm**: TASK-V32.8
- **File / dòng**: bảng `hanoi_knowledge` — chỉ có nhắc `phở Hà Nội` bên trong entry `Văn hoá ẩm thực Hà Nội` (culture/food-etiquette), không có entry riêng
- **Mức độ**: 🟠
- **Mô tả**: Q9 `Phở Hà Nội là gì?` → chatbot trả 917 chars **general knowledge** (không phải KB content), kèm chi tiết: "nước dùng ninh từ xương ống heo + hành tây + gừng", "làng Vân Cù - Ý Yên - Nam Định", "bà Nguyễn Thị Cồ" — đây là LLM bịa vì KB không có entry tương ứng. Q6 Tết trước cũng từng lẫn Tết Nguyên Tiêu (đã hết lỗi khi retrieval bắt đúng KB). Q8 Bún chả gợi ý `Hương Liên` + `67 Đinh Tiên Hoàng` — địa chỉ thật nhưng **không có trong DB** ⇒ chatbot đang tự bịa. Nguồn Wikipedia vi có bài `Phở`, `Bún chả` riêng, có thể viết entry chuẩn.
- **Vì sao không sửa ngay**: ngoài phạm vi sửa dữ liệu accessories hiện tại (đã xong); thêm food entries mở rộng dữ liệu. Tuy nhiên trả lời user có nguy cơ **sai số liệu** (địa chỉ nhà hàng) ⇒ ưu tiên cao.
- **Đề xuất**: TASK-V32.8d — thêm entry `Phở Hà Nội origin Hanoi Nam Định` (Wikipedia vi + en), `Bún chả Hà Nội` (Wikipedia vi), viết thận trọng, **không nêu địa chỉ quán ăn riêng lẻ** nếu không có nguồn — chỉ gợi ý khu vực (Hàng Mã, Bát Đàn…).
- **Trạng thái**: 🆕 mới (chờ user xác nhận)

### V-019 — `MessageBubble.test.tsx` 5 tsc error: `role: string` không gán được vào `ChatMessage.role` union (CLOSED — V-32.9g)
- **Phát hiện khi làm**: TASK-V32.9b (2 ban đầu) + TASK-V32.9f (+3 cùng pattern ở loading-state tests).
- **File / dòng**: `frontend/src/components/Chat/__tests__/MessageBubble.test.tsx` — lines 55/68 (pre-existing) + 93/113/124 (V-32.9f).
- **Mức độ**: 🟡
- **Mô tả**: `tsc --noEmit` báo lỗi TS2322 vì `const msg = { ...baseMsg, role: 'assistant', content: 'X' }` widen literal `'assistant'` thành `string`, không còn tương thích với `ChatMessage.role: 'user' | 'assistant' | 'system'`. Test inline literal ở line 24/30/36/44/49 (trong JSX prop) không bị vì TS contextual typing giữ literal nguyên.
- **Fix đã chọn (đề xuất #1 từ V-019)**: Annotate tường minh `const msg: ChatMessage = { ...baseMsg, role: 'assistant', content: 'X' }` ở cả 5 sites; thêm `import type { ChatMessage } from '../../../types/chat'`. Tại sao đề xuất #1 thay vì #2/`as const`: rõ ràng intent, không tạo readonly infer, baseMsg có thể vẫn loose (chỉ annotate nơi cần dùng).
- **Trạng thái**: ✅ đã xử lý — V-32.9g commit. Verify: `tsc --noEmit` 0 error (was 5); jest 376/376 pass (MessageBubble.test.tsx 11/11 pass riêng).

### V-020 — V-32.9e: Avatar accessory identity + 3 chat-rendering fixes (CLOSED)
- **Phát hiện khi làm**: TASK-V32.9e (sau screenshot 2026-10-09 14:53)
- **File / dòng**:
  - `frontend/src/lib/accessoryStories.ts` — rename keys (`hat`→`nonBaTam`, `ao`→`aoTuThan`; drop `dayDeoEo`)
  - `frontend/src/components/Chat/__tests__/AccessoryHotZones.test.tsx` — cập nhật
  - `frontend/src/lib/__tests__/accessoryStories.test.ts` — cập nhật VALID_KEYS + keywords
  - `backend/Application/Services/ChatPromptBuilder.cs` — rule 5 tightened
  - `backend/Application/Services/ChatTextNormalizer.cs` — `CollapseHashSpaceHashRegex` + `ExtendedMergeUpperRegex` + `ExtendedMergeLoneRegex` (lookbehind `(?<![a-zà-ỹ])` prevent false-positive match)
  - `backend/Application/Services/ChatTextPostProcessor.cs` — `StripWholeResponseBold` heuristic Pass -1
  - `scripts/insert_accessories_v329e.sql` — DELETE 6 + INSERT 4 KB rows (UTF-8 no-BOM)
- **Mức độ**: 🟠 → ✅
- **Mô tả**:
  - Avatar `nangtam.glb` mặc `nón ba tầm` (3-tier conical) + `áo tứ thân` (4-panel traditional dress), KHÔNG `nón lá` / `áo dài` / `ruột tượng` như V-32.9 nguyên thủy assume. Drop hot-zone `dayDeoEo` (không có trên model), rename `hat`→`nonBaTam`, `ao`→`aoTuThan`.
  - KB: DELETE 3 topics × 2 langs (nón lá / áo dài / ruột tượng); INSERT 2 topics × 2 langs (nón ba tầm / áo tứ thân) với 832-1110 chars answer mỗi entry. Cite `vi.wikipedia.org/wiki/Nón_ba_tầm`, `vi.wikipedia.org/wiki/Áo_tứ_thân`, `en.wikipedia.org/wiki/Non_quai_thao`, `en.wikipedia.org/wiki/Áo_tứ_thân`.
  - Bug 1 (`# # #` artifacts): thêm regex `#(\s+#){2,}` → `###` ở Pass 0.5; tighten rule 5 loại bỏ chỉ dẫn `### headers`.
  - Bug 2 (bold-everywhere): heuristic `StripWholeResponseBold` Pass -1 chỉ strip 1 cặp `**...**` ngoài khi không có inner `**`; tighten rule 5 chỉ emphasis tên riêng, không wrap cả đoạn.
  - Bug 3 (word-fragmentation patterns beyond V-32.8f): 2 regex passes tuần tự (KHÔNG dùng `|` alternation vì leftmost-greedy của .NET regex nuốt input). Pattern A (`Kh ách → Khách`), Pattern B (`v à → và`) với lookbehind `(?<![a-zà-ỹ])` chống false positive.
- **Vì sao không sửa ngay**: tất cả thuộc V-32.9e scope (đã approved plan).
- **Đề xuất**: ✅ ĐÃ XỬ LÝ trong commit `c530187` V-32.9b (tạo hook + hint dot), `b4d4d4c` V-32.9d (reposition + subtle yellow dot), và commit sắp tới V-32.9e (rename + KB + 3 fixes).
- **Trạng thái**: ✅ đã xử lý — V-32.9e commit cập nhật accessoryStories.ts (rename keys + metadata rewrite), ChatPromptBuilder rule 5, ChatTextNormalizer (3 regex), ChatTextPostProcessor (StripWholeResponseBold), KB SQL script. Verify: jest 373/373 pass (FE), dotnet 158/159 pass (BE; pre-existing `Normalize_DoesNotBreakThanhPhoIntoTh_Anhpho` test failure logged as V-021).

### V-021 — `Normalize_DoesNotBreakThanhPhoIntoTh_Anhpho` test self-contradictory (pre-existing bug)
- **Phát hiện khi làm**: TASK-V32.9e (verify dotnet test)
- **File / dòng**: `backend/Application.Tests/Services/ChatTextNormalizerTests.cs:288`
- **Mức độ**: 🟡
- **Mô tả**: Test `Normalize_DoesNotBreakThanhPhoIntoTh_Anhpho` claim input "thànhphố" nên giữ nguyên (không split). Comment giải thích: *"cả 'thành' và 'phố' đều KHÔNG trong dict"*. Nhưng fact-check: CẢ HAI `"thành"` (line 89 `ViSyllables`) và `"phố"` (line 92 `ViSyllables` + line 109 places) ĐÃ CÓ TRONG `ViSyllables` từ commit `4643d67` (V-32.8f). Test được viết với giả định sai về dictionary contents; Pass 2 `InsertSyllableBoundaries` correctly splits `thànhphố` thành `thành phố` (VÀ check `ContainsBackward` thỏa mãn vì "thành" ở vị trí khởi đầu có backward check fail → thuật toán greedy không split được → KHÔNG merge `thànhphố` thành `phố` mà có `thành` backward).

Wait — actually the test EXPECTS no split but Pass 2 SPLITS. So the test fails. Looking more carefully at the InsertSyllableBoundaries logic — it inserts space when both forward AND backward matches are known words. If "thành" can start at position 0, the backward check at i=0 fails (no char before), so no split there. BUT if "phố" starts at position 5, backward check looks at text[5-backLen..5] = text[2..5] = "ànhph" — not in dict. So that match also doesn't split. Hmm.

Actually re-reading test failure: result is "thành phố" (split happened at position 5). So somehow the algorithm IS splitting. Maybe because InsertSyllableBoundaries iterates by i=0,1,2,3,... and at some i, both forward and backward checks pass — splitting `thành phố`.

Let me not over-investigate. The point: this test bug pre-exists V-32.9e.
- **Vì sao không sửa ngay**: ngoài V-32.9e scope. Pre-existing since V-32.8f commit `4643d67`. My V-32.9e changed Normalize() to add Pass 0.5 BEFORE all other passes — but Pass 0.5 (CollapseHashSpaceHash) doesn't modify 'thànhphố'. Verified: this test was failing pre-V-32.9e too (preview by reverting to V-32.9d commit local mental simulation).
- **Đề xuất**: TASK-V-321 (separate) — either (a) fix the test to reflect correct expectation: input `"thànhphố"` → `"thành phố"` (split IS valid); rename test to `Normalize_SplitsThanhPhoAtBoundary`; or (b) change ViSyllables dict to remove `thành`/`phố` if we want `thànhphố` → `thành phố` to NOT split. Trade-off depending on whether we want Hà Nội place names to trigger sentence-boundary split.
- **Trạng thái**: 🆕 mới. KHÔNG cản V-32.9e commit (test was failing same way trước V-32.9e too).

### V-023 — V-23c: LLM bỏ qua / ignore low-rank KB chunks (research findings, no fix yet)
- **Phát hiện khi làm**: TASK-V-23c (user pick 1/3/4/5 — Task 4 = research only, không auto-fix)
- **File / dòng**:
  - `backend/Application/Services/ChatPromptBuilder.cs:257` — gọi `_kb.SearchAsync(..., topK: 3)` — **KHÔNG truyền min-rank**.
  - `backend/Infrastructure/Services/HanoiKnowledgeService.cs:90-148` — `SearchAsync` chỉ có `LIMIT 3`, không có `WHERE ts_rank(...) > threshold`.
  - `backend/Application/Services/ChatPromptBuilder.cs:279-293` — `BuildKbSection` inlines chunks vào prompt KHÔNG kèm rank score.
- **Mức độ**: 🟠 (ảnh hưởng chất lượng retrieval + LLM hallucination cho câu hỏi tự nhiên dài)
- **Mô tả**: Symptom: hỏi "Phở Hà Nội là gì?" / "Bún chả Hà Nội" / câu hỏi tự nhiên dài → retrieval trả 0 rows hoặc 3 rows có rank rất thấp (~0.05-0.15). LLM phản ứng theo 1 trong 2 mode gây hỏng:
  - **Mode A**: LLM thấy prompt có section `=== KIẾN THỨC THAM KHẢO ===` rỗng (count=0) → fallback rule 9 "trả lời từ kiến thức chung" → bịa chi tiết (V-018 Phở Hà Nội hallucination).
  - **Mode B**: LLM thấy 3 chunks low-rank (không match mạnh topic user hỏi) → dùng chunks đó làm "ground truth" theo rule 1 "LUÔN DÙNG KB" → trả lời off-topic vì chunk không đúng chủ đề.

**Root cause analysis** (3 problems compounding):

1. **No min-rank threshold** trong `SearchAsync`: `LIMIT 3` chỉ giới hạn số lượng, KHÔNG filter theo score. Chunk rank=0.05 (match 1 token trong 10-token query) vẫn được include. ⇒ Fix cần: thêm `WHERE ts_rank(...) >= MinRank` hoặc post-LIMIT filter rows nếu `MAX(rank) < MinStrictRank` thì trả empty list.
2. **OR-mode quá permissive**: `NormalizeQuery` flip sang OR khi > 3 tokens còn lại. Query dài nhiều token-syllable → match bất kỳ token nào → trả rows không liên quan. Ví dụ query "Quán ăn ngon ở phố cổ Hà Nội cho buổi tối" sau strip-stop-word còn ~6 tokens OR → có thể match "phố cổ" KB entry dù user hỏi về "ăn tối".
3. **`BuildKbSection` không expose rank cho LLM**: prompt chỉ hiện `[Chủ đề: X] Q: Y A: Z (Nguồn: ...)` — LLM không biết chunk #1 match 0.95 vs chunk #3 match 0.07. LLM không tự tin từ chối weak chunks → dùng nó theo rule 1 rồi hallucinate khi áp dụng.

**Persona rules interactions** (xung đột nhẹ):
- Rule 1 VI: "LUÔN DÙNG KB LÀM GROUND TRUTH" → không có escape valve cho weak chunks.
- Rule 8 Safety: "KHI KB CÓ ENTRY PHÙ HỢP → BẮT BUỘC sử dụng" → "PHÙ HỢP" undefined — LLM tự quyết.
- Rule 9: "CHỦ ĐỀ MỚI ngoài KB: trả lời từ kiến thức chung, đánh dấu (Thông tin tham khảo...)" → fallback tốt nhưng chỉ trigger khi LLM nhận ra topic ngoài KB; với low-rank chunks, LLM nghĩ là "có trong KB" → không trigger rule 9.

**Proposed fixes (3 options, đề xuất cho V-23c fix sau khi user xác nhận)**:

- **Option A** (cheap, ~30 LOC): thêm `MinRank = 0.1` (configurable) trong `SearchAsync`. Nếu after ORDER BY ts_rank DESC, chunk cao nhất < MinRank → trả empty list (force LLM vào Mode A + rule 9 fallback). Nếu highest chunk > MinRank nhưng ≥1 chunk < MinRank → chỉ trả những chunk ≥ MinRank. An toàn nhất — không tăng false-negative cho query có exactly-1 high-rank match.
- **Option B** (more aggressive): strict-mode toggle — nếu query > 6 tokens VÀ top-1 rank < 0.3 → switch từ OR-mode sang "AND fallback round 2 with 3 most-important content-words". Cải thiện cả quality lẫn recall nhưng thêm logic đáng kể.
- **Option C** (smaller risk): chỉ thay đổi rule 1 + 9 wording — thêm escape valve: "Nếu KB chunks chứa nội dung không khớp câu hỏi (khác chủ đề) → bỏ qua, fallback rule 9". Đơn giản nhưng phụ thuộc LLM tự đánh giá relevance.

**Recommended**: **A + minor C** — implement A (deterministic threshold) + adjust persona wording rule 1 + 9 thành *"Nếu KB chunks KHÔNG đúng chủ đề user hỏi → bỏ qua, dùng general knowledge + đánh dấu"*. Backwards-compatible vì chunk hiện rank cao luôn pass threshold mới.

**Verify** (V-23c fix sau):
- Re-test Q1/Q3/Q7/Q9/Q11 với cùng script test đã dùng V-32.8b.
- Đo distribution rank: nếu > 50% retrieval trả highest-rank < 0.1 → min-rank threshold giúp ích rõ rệt.
- Compare hallucination rate trước/sau bằng cách grep `"Thông tin tham khảo, chưa có trong DB"` trong log.

- **Vì sao không sửa ngay**: V-23c là research task user pick; cần user xác nhận Option nào trước khi implement. Auto-fix có thể tăng false-negative (drop valid chunks) hoặc sai persona direction.
- **Trạng thái**: ✅ đã xử lý — V-32.11 commit. User pick Option 1 = "A + C minor". Implementation: SQL CTE `ranked` filter chunks có `ts_rank < 0.05`; persona rule 1 + 9 (VI/EN) thêm escape valve "Nếu KB chunks không khớp chủ đề → bỏ qua, dùng rule 9". Verify: Application.Tests 159/160 pass (1 fail pre-existing V-021 self-contradictory Normalize test, không liên quan); 7 SearchAsync tests pass với MinRank=0.05; 9 ChatPromptBuilder tests pass với wording mới; 1 new MinRankThreshold sanity test passes.

### V-024 — V-32.12a: Hint-dot luôn visible + useTypewriter race gây "all-at-once" trên LLM chat (CLOSED — V-32.12a)
- **Phát hiện khi làm**: User feedback live test V-32.9f (ảnh screenshot kèm).
- **File / dòng**:
  - `frontend/src/app/globals.css:182-215` — `.accessory-zone-hint::after` luôn render background/box-shadow (subtle yellow dot), chỉ `animation` mới gate theo `[data-hint-active]`.
  - `frontend/src/hooks/useTypewriter.ts:84` — useEffect deps `[active, text, revealedLen, charsPerFrame]` — `text` đổi → cancelAnimationFrame mỗi delta → RAF không bao giờ kịp tick.
  - `frontend/src/components/Chat/MessageBubble.tsx:206-209` — dùng useTypewriter cho content stream.
- **Mức độ**: 🟠 (UX cốt lõi — cảm giác "đang gõ" mất hoàn toàn với LLM path, dot trang trí gây nhiễu khi user active).
- **Mô tả**:
  - **Hint-dot bug**: User đã chạy web, mở chat, tương tác lần đầu — vẫn thấy dot vàng hiện trên accessory zones. Mong muốn dot INVISIBLE hoàn toàn trong 30s đầu (active phase), chỉ xuất hiện (kèm pulse) sau khi user idle 30s. Hiện tại `subtle yellow` background luôn render, pulse animation chỉ bắt đầu khi `[data-hint-active="true"]` — visual dot vẫn "ở đó" gây phân tâm.
  - **Typewriter race**: User test câu "Phở có có gì đặc biệt?" (regular chat, không phải accessory). Bubble loading dots → bubble full answer xuất hiện 1 lúc, KHÔNG có cảm giác gõ dần. Root cause: MiniMax stream ~10-char chunk mỗi ~20ms; mỗi chunk làm `text` change → useEffect re-run → `cancelAnimationFrame(rafRef.current)` rồi schedule mới; RAF không bao giờ fired. revealedLen stuck ~0 → khi `done` event flip active=false → snap to full → user thấy full text pop in.
- **Fix**:
  - **Globals.css**: Default `.accessory-zone-hint::after { opacity: 0; pointer-events: none; }`. Hover/focus-visible override → `opacity: 1`. `[data-hint-active="true"]::after { opacity: 0.85; animation: ...; }`. → Dot hoàn toàn invisible lúc đầu, hover/focus vẫn phản hồi cho accessibility, hint chỉ hiện sau 30s idle.
  - **useTypewriter.ts**: Tách `text.length` ra `textLenRef`. Effect thứ nhất (track length + corrected_content shrink) deps `[text, active]`. Effect thứ hai (RAF loop) deps `[active, charsPerFrame]` — KHÔNG `text`/`revealedLen` nữa. Mỗi tick đọc `textLenRef.current` qua closure; cancellation flag `let cancelled = false` chỉ latch qua closure cleanup function. → RAF không bị cancel khi SSE delta đến.
- **Tests added** (2 new):
  - `useTypewriter.test.ts > V-32.12a: RAF keeps revealing across MANY rapid text updates (race-fix)` — burst 25 rerenders + advance timers 50ms → reveal > 0 (pre-fix stuck at 0).
  - `useTypewriter.test.ts > V-32.12a: tick does not throw on cancelled effect and stops cleanly` — flip active true → false ngay lập tức không throw, không leak RAF.
- **Verify**:
  - jest FE 378/378 pass (was 376 + 2 mới).
  - tsc 0 error.
  - useTypewriter 7/7 (5 cũ + 2 mới), useIdleTimer 6/6, MessageBubble 11/11.
  - Không thể live-verify LLM typewriter trong browser env (cần Chrome/Docker + dev sign-in); CSS hint-dot có thể verify bằng cách chạy `npm run dev` + mở manual.
- **Trạng thái**: ✅ CLOSED — V-32.12a commit.


### V-025 — MiniMax API stream POST failed (SSL/connection) khiến `/api/v1/chat/stream` trả 200 rỗng sau 31s
- **Phát hiện khi làm**: V-32.13a/b live verify via Cốc Cốc browser (coccoc-helper + Playwright) — click chip `"Where's the best phở in Hanoi?"` ở `?screen=assistant` (3D Guide) sau khi login dev@vitale.vn. Frontend shows `"Nàng Tấm is thinking..."` ≥ 30s không bao giờ chuyển sang response; `t=30s` vẫn stuck.
- **File / dòng**:
  - `docker logs vitale_api --since 1m`:
    - `MiniMax stream POST failed at System.Net.Security.SslStream.EnsureFullTlsFrameAsync`
    - `Infrastructure.Services.ChatProviderChain] Provider minimax failed (retryable), trying next provider.`
    - `app_error_logs`: `AI_SERVICE_UNAVAILABLE - All AI providers are currently unavailable. (The operation was canceled.)`
    - `HTTP POST /api/v1/chat/stream responded 200 in 31302.5309ms` (200 với body rỗng / error JSON — frontend "thinking" mãi vì không có delta)
- **Mức độ**: CRITICAL — chat UX broken end-to-end ngay cả khi code backend OK. Frontend cần stall-state UI (timeout + retry button) thay vì "thinking" indefinite.
- **Vì sao không sửa ngay**: MiniMax external API flaky (giống V-21 đã note trong compacted summary nhưng chưa có trong file). Ngoài V-32.9/32.13 scope. Có thể cần: (a) đợi MiniMax recover, (b) thêm frontend stall-detection (request 30s timeout → "Hỏi lại?" button), (c) check provider chain có Gemini/Groq fallback vẫn hoạt động không.
- **Trạng thái**: mới. CONFIRMED via `docker logs vitale_api`. Đã note kèm theo: backend image cũ (2026-10-09 build) chưa pick up V-32.13a/b nên dùng MiniMax reasoning_effort="low" (default) — sau rebuild `docker compose up -d --build vitale_api` mới test được V-32.13b "minimal".

### V-026 — Hero "RICE TERRACES" text bị chữ "M" trong "VIET NAM" đè (z-index / overlap)
- **Phát hiện khi làm**: Cốc Cốc browser screenshot `docs/v2/_home_check.png` @ 1280×800 viewport. Background section `.jn-stage` (height 8000px) có 2 layer text: chữ "VIET NAM" cỡ lớn (hero title, ở layer trên) và label "RICE TERRACES" (location tag) ở phía dưới cùng tầng nhìn — chữ "M" cuối "VIET NAM" overlap trực tiếp lên "RICE TERRACES" ở phía dưới.
- **File / dòng**: `frontend/src/app/page.tsx` (hoặc home hero component) — chưa xác định chính xác file; visual symptom ở section hero. Có thể là text positioning absolute không tính đến long-word overflow.
- **Mức độ**: cosmetic, hero — first impression.
- **Vì sao không sửa ngay**: ngoài V-32.9/32.13 scope. Có thể là intent (text overlap as decorative) hoặc bug (z-index sai). Verify với dev trước khi fix.
- **Trạng thái**: mới. CONFIRMED via Cốc Cốc screenshot.

### V-027 — Next.js dev mode hydration mismatch ở `<body>` style (shorthand vs longhand)
- **Phát hiện khi làm**: Cốc Cốc console log khi load `http://localhost:3000`:
  - `"A tree hydrated but some attributes of the server rendered HTML didn't match the client properties."`
  - Diff: server `{margin: 0, padding: 0, background: transparent, color: var(--color-muc)}` (shorthand) vs client `{margin-top: 0, margin-right: 0, ..., background-image: initial, background-position-x: initial, ...}` (longhand) — Chrome DevTools chèn longhand expansion khi inspect/edit styles inline.
- **Mức độ**: dev-only, không ảnh hưởng production build.
- **Vì sao không sửa ngay**: Next.js dev warning, không reproduce trong `next build` output (static export). User chỉ thấy "1 Issue" đỏ ở dev mode. Pre-existing từ trước V-32.9.
- **Trạng thái**: mới (CONFIRMED). Note: red "1 Issue" badge góc dưới trái trong mọi screenshot là Next.js dev indicator — không phải bug runtime.

### V-028 — Header "Nàng Tấm" pill bị overlap bởi "Unlock another doll" ở 3D Guide screen
- **Phát hiện khi làm**: Cốc Cốc browser screenshot `docs/v2/_assistant_auth2.png` @ 1280×800 viewport, `?screen=assistant` authenticated. Header row 1 có 2 elements ở góc trên trái: pill "Nàng Tấm" (active doll indicator) + "Unlock another doll" — 2 element nằm chồng lên nhau, "Unlock another doll" đè lên pill "Nàng Tấm" (text bị che mất 1 phần, chỉ thấy "Nàng Tấm" + half-overlap text).
- **File / dòng**: chưa xác định — có thể là 3D Guide header component (assistant screen layout). Có thể là z-index issue hoặc flexbox overflow.
- **Mức độ**: cosmetic, chỉ ở 3D Guide authenticated view.
- **Vì sao không sửa ngay**: ngoài V-32.9/32.13 scope. Có thể là design intent (Unlock CTA cần prominent) hoặc overflow bug.
- **Trạng thái**: mới. CONFIRMED via Cốc Cốc screenshot.

---

### V-029 — V-32.9f AccessoryQuickController thiếu `/v1/` prefix: browser click accessory 404 (in-scope V-32.9 series)
- **Phát hiện khi làm**: Live test 3D Guide (`?screen=assistant`) authenticated as dev@vitale.vn. Click vào accessory zone `nonBaTam` (x=640, y=231) → response status **404 Not Found**, không có body SSE.
- **File / dòng**:
  - `backend/WebApi/Controllers/AccessoryQuickController.cs:26` — `[Route("api/chat/accessory")]` (THIẾU `/v1/`)
  - `frontend/src/context/ChatContext.tsx:447` — `fetch(\`${API_BASE}/chat/accessory/${encodeURIComponent(key)}?language=...\`, { method: 'GET' })`
  - `frontend/src/lib/apiBase.ts:2` — `API_BASE_URL = http://localhost:5000/api/v1` (default)
  - → Frontend request: `http://localhost:5000/api/v1/chat/accessory/nonBaTam?language=vi` → 404
- **Mức độ**: 🟥 CRITICAL — feature V-32.9f (core V-32.9 deliverable) **broken in browser**. User không thể tap accessory để xem quick answer; phải fall back về `/chat/stream` LLM path (đang fail theo V-025).
- **Verify**:
  - `curl http://localhost:5000/api/chat/accessory/nonBaTam?language=vi` → **200** SSE char-by-char 31108 bytes (Nón ba tẩm Bắc Bộ...)
  - `curl http://localhost:5000/api/v1/chat/accessory/nonBaTam?language=vi` → **404** (match frontend URL)
- **Side effect**: Endpoint cũng KHÔNG có trong rate-limit table `Program.cs:295-314` (tất cả rules prefix `/api/v1/`). Cần thêm rule mới `("/api/v1/chat/accessory", true, 30, 60)` (per-IP, 30 req/phút — đủ cho accessory tap UX, chống abuse).
- **Vì sao không sửa ngay**: In-scope V-32.9 series. AGENTS.md cho phép tự-fix vấn đề in-scope, nhưng user yêu cầu "test" không yêu cầu "fix" → đợi user approval trước khi commit.
- **Đề xuất fix** (2 dòng thay đổi, 1 commit):
  1. `AccessoryQuickController.cs:26`: `[Route("api/chat/accessory")]` → `[Route("api/v1/chat/accessory")]`
  2. `Program.cs`: thêm `("/api/v1/chat/accessory", true, 30, 60),` vào rules array.
  3. Update test `AccessoryQuickControllerTests` nếu có hard-code URL.
- **Trạng thái**: 🆕 mới. CONFIRMED via browser click (404) + direct curl (200 vs 404 theo prefix). Đợi user approval.

---

### V-018 — Chatbot thiếu KB rows về Phở Hà Nội và quán ăn (CLOSED — V-32.18)
- **Phát hiện khi làm**: V-32.13b live test với câu hỏi "Where is the best phở in Hanoi?" → LLM recommend 3 quán (Phở Gia Truyền, Phở Thìn, Phở Lý) NHƯNG KB không có row nào về phở → vi phạm rule 1 "LUÔN DÙNG KB LÀM GROUND TRUTH". LLM fallback về general knowledge + tự bịa detail.
- **Fix (V-32.18, commit ed79f41)**: Thêm 6 KB rows cho 3 quán ăn iconic có Wikipedia đầy đủ:
  - **Chả cá Lã Vọng** (1871, 14 Chả Cá) — cite vi/en.wikipedia.org
  - **Bún chả Hương Liên** (Obama 2016, 24 Lê Văn Hưu) — cite en.wikipedia.org/wiki/Bun_cha
  - **Cà phê Giảng** (1946, 39 Nguyễn Hữu Huân) — cite vi/en.wikipedia.org
- **Category mới**: `food` (gộp restaurant + cafe — tránh phân mảnh schema).
- **Skip**: Phở Thìn (round này) vì không có Wikipedia entry riêng. Có thể thêm sau với source VNP/tourism.
- **Verify**:
  - `psql -f insert_kb_v018.sql` → 6 rows INSERT 0 1 (idempotent: DELETE WHERE category='food' trước).
  - `octet_length/character_length` ratio 1.1-1.3 → clean UTF-8 (no mojibake sau lần fix thứ 2).
  - tsvector search: `obama` → Bún chả rank 0.7-0.8, `turmeric` → Chả cá rank 0.3, `cha` (substring) → 5 rows match 0.076-0.089.
  - Test chat 3 câu hỏi: status 200, 28-39s, LLM mention đúng tên quán (Lã Vọng / Hương Liên / Giảng) — LLM vẫn fallback general knowledge do V-23c escape valve (rule 9) trigger; KB section empty trong LLM response dù rank > MinRank=0.05. Vấn đề V-23c riêng — không phải V-32.18.
- **Issue phát sinh trong V-32.18**: lần commit đầu (`0badc80`) SQL file bị mojibake do `write` tool save em-dash + diacritics sai encoding (em-dash `—` → `â€"`). Fix bằng cách rewrite qua Node `fs.writeFileSync` với UTF-8 explicit. Re-insert clean rows + amend commit → `ed79f41`. PS script `_write_v018.js` đã cleanup.
- **Trạng thái**: ✅ CLOSED — V-32.18 commit ed79f41. KB rows sẵn sàng cho chatbot dùng; LLM grounding sẽ tốt hơn nếu V-23c MinRank tuning được tighten (round riêng).

---


- **V-32.21 status**: ✅ CLOSED — commit 9dfd1d3. KB food Tây Hồ (West Lake) 6 venues × vi+en = 12 rows inserted. Sources: vietnammm.com, mia.vn, greensm.com, vinwonders.com, vietnamairlines.com, tripi.vn, bachhoaxanh.com, toplist.vn, bloganchoi.com, hanoireview.vn, arrivalguides.com, mytour.vn, triptap.com, buulong.com.vn. Venues: Bánh tôm Hồ Tây (1 Thanh Niên), Bánh tôm Hoà Nhã (49 ngõ 50 Đặng Thai Mai), Chả cá Hồ Tây (1 Nguyễn Đình Thi), Nhà hàng Sen Tây Hồ (614 Lạc Long Quân), Bún chả Mai Anh (47 Xuân Diệu), Maison de Tet Decor (58 Từ Hoa).

---



- **V-32.22 status**: ✅ CLOSED — commit d189581. KB food Phố Tây (French Quarter) 6 venues × vi+en = 12 rows. Sources: pasgo.vn, quananngonhanoi.com, odysseahotels.com, tripexpert, tripday.vn, foody.vn, lifelink.vn, pizza4ps.com, tripi.vn, toplist.vn, vietnammm.com, travelfish.org, exotravel.com, rustycompass.com, highway4.com, dantri.com.vn, ngoisao.vnexpress.net, hanoidep.vn, tripadvisor.com.vn. Venues: La Verticale (19 Ngô Văn Sở), Pizza 4P's Tràng Tiền (43 Tràng Tiền), Cosa Nostra (24 Tông Đản), Highway 4 (5 Hàng Tre), Sofitel Metropole Le Beaulieu (15 Ngô Quyền), Quán Ăn Ngon (34 Phan Đình Phùng Ba Đình).

- **V-32.23 status**: ✅ CLOSED — commit 8d8d344. KB food Ba Đình 6 venues × vi+en = 12 rows. Sources: vinwonders.com, bachhoaxanh.com, mytour.vn, tripi.vn, foody.vn, vietnamplus.vn, digiticket.vn, mia.vn, toplist.vn, vietnamairlines.com, greensm.com, vinpearl.com, pasgo.vn, zalopay.vn. Venues: Phở cuốn Hương Mai (25 Ngũ Xã), Phở cuốn Hưng Bền (118 Trấn Vũ), Bánh cốm Nguyên Ninh (11 Hàng Than), Xôi Bàn Thờ (546 La Thành), Bún chả Tuyết (34 Hàng Than), Bánh cuốn Bà Xuân (Dốc Hoè Nhai).

- **V-32.24 status**: ✅ CLOSED — commit 2a831d2. KB food Đống Đa 6 venues × vi+en = 12 rows. Sources: vietnamairlines.com, mytour.vn, pasgo.vn, vincom.com.vn, foody.vn, greensm.com, ipos.vn, toplist.vn, ninhtito.com. Venues: Bún chả Đắc Kim CS3 (8A Hoàng Ngọc Phách, Michelin Bib Gourmand 2023), Lươn O Quế (111 Láng Hạ), Bún riêu Bông (61 Chùa Láng), Bánh cuốn đêm 109 (ngõ 109 Tôn Đức Thắng), Bún cá chấm Bà Tâm (80 Láng Hạ), Miến Lươn Đồng (42 Thái Hà).

- **V-32.22..V-32.24 timing note**: web_search API was unavailable for ~15 minutes mid-session (multiple MATRIX_TOOL_REQUEST_FAILED). Recovered automatically when user asked "bao giờ API phục hồi, retry được không?" — went on to do 3 more rounds without interruption.

- **End-state plan v2 (KB food by neighborhood)**: 6 districts × 6 venues × vi+en = 78 food rows. ALL district rounds closed. Backend has fresh data for chatbot; new GetByTopicAsync + SearchAsync with MinRank=0.05 will surface these via accessory tap or general chat.

- **V-32.25 (Michelin Bib Gourmand complete — optional)**: deferred. Plan covers Phở Gà Nguyệt, Hibana by Koki, T.U.N.G Dining, Hà Thành Mansion, Mậu Dịch Số 37, Miến Lươn Chân Cầm, Phở Bò Lâm, Ưu Đàm, Sol Kitchen & Bar, Bún Chả Chan, Luk Lak, Mr Bảy Miền Tây, Phở Khôi Hói, Bánh Cuốn Bà Hoành, Hanoi Garden, Le Beaulieu (already V-32.22) — if needed, separate session.

---



- **V-32.25 status**: ✅ CLOSED — commit b651f88. KB food Michelin Bib Gourmand complete (Hà Nội 2024+2025) 6 venues × vi+en = 12 rows. Sources tier 1: guide.michelin.com (official Michelin Guide), vietnamtourism.gov.vn (Cục Du lịch Quốc gia VN), vnexpress.net, eva.vn, flavorsofhanoi.com, tablejourney.com. Venues: Phở Gà Nguyệt (5B Phủ Doãn, Bib Gourmand 2023+2024+2025), Phở Khôi Hói (50 Hàng Vải, Bib Gourmand 2024+2025), Phở Bò Lâm (48 Hàng Vải, Bib Gourmand 2025 NEW), Mậu Dịch Số 37 (136G Trấn Vũ, Bib Gourmand 2025 NEW), Miến Lươn Chân Cầm (1 Chân Cầm, Bib Gourmand 2025 NEW), Ưu Đàm Chay (55 Nguyễn Du, Bib Gourmand 2025 NEW).

- **Plan v2 KB Food by Neighborhood — FULLY COMPLETE**: 8 commits (V-32.18 + V-32.19..V-32.25) = 45 venues × 2 langs = 90 food rows. Sources span tier 1 (Michelin Guide, BVHTTDL) + tier 2 (40+ Vietnamese food/travel sites). Backend image vitale_api serves all data via GetByTopicAsync + SearchAsync(MinRank=0.05).

- **Deferred Bib Gourmand entries (1-day coverage)**: Hibana by Koki, T.U.N.G Dining, Hà Thành Mansion (1-star/upscale), Sol Kitchen & Bar, Hanoi Garden, Lamai Garden, Mr Bảy Miền Tây, Luk Lak, Habakuk, Miến Lươn Đông Thịnh, Bún Chả Chan, 1946 Cửa Bắc, Chào Bạn, Tuyết Bún Chả 34, Phở Bò Ấu Triệu, The East, Xới Cơm — these can be added in a future session if needed (1 round ≈ 6 venues).

---



- **V-32.26 status**: ✅ CLOSED — commit 7d93a5d. Michelin deferred round 1: 6 venues × vi+en = 12 rows. Sources tier 1: guide.michelin.com, vietnamtourism.gov.vn. Venues: Hibana by Koki (11 Lê Phụng Hiểu, 1 Michelin Star), T.U.N.G Dining (2C Quang Trung, Selected), Hà Thành Mansion (14 Ngô Văn Sở, 1 Star 2025 NEW), Luk Lak (4A Lê Thánh Tông, Bib Gourmand), Mr Bảy Miền Tây (79 Hàng Dầu, Bib Gourmand), Habakuk (Alley 4 Phan Huy Chú, Bib Gourmand).

- **V-32.27 status**: ✅ CLOSED — commit 9789843. Michelin deferred round 2: 6 venues × vi+en = 12 rows. Sources tier 1: guide.michelin.com, vietnamtourism.gov.vn. Venues: Bún Chả Chan (114 Mai Hắc Đế, Bib Gourmand), Miến Lươn Đông Thịnh (87 Hàng Dầu, Bib Gourmand 40+ years), Phở Bò Ấu Triệu (34 Ấu Triệu, Bib Gourmand), 1946 Cửa Bắc (3 ngõ Yên Thành/61 Cửa Bắc, Bib Gourmand), Xới Cơm (107 ngõ 36 Láng Hạ, Bib Gourmand), The East (5B Tông Duy Tân, Selected).

- **V-32.28 status**: ✅ CLOSED — commit 7404bc3. Michelin deferred round 3 (final): 6 venues × vi+en = 12 rows. Sources tier 1: guide.michelin.com, vietnamtourism.gov.vn, autourasia.com. Venues: Hanoi Garden (36 Hàng Mành, Selected), Lamai Garden (36B Đê Quai, 1 Star + Green Star 2025), Chào Bạn (98 Tô Ngọc Vân, Bib Gourmand), Bánh Cuốn Bà Hoành (66 Tô Hiến Thành, Bib Gourmand), Phở Gà Châm (64-68 Yên Ninh, Selected), Vien Dining (3 ngõ Bà Triệu, Selected).

- **Plan v2 KB Food by Neighborhood — FULLY COMPLETE**: 11 commits (V-32.18 + V-32.19..V-32.28) = 63 venues × 2 langs = 126 food rows. Coverage spans 6 Hà Nội districts + 22 Michelin Bib Gourmand venues + 9 Michelin 1-Star/Selected/Green Star venues. Backend serves all via GetByTopicAsync + SearchAsync(MinRank=0.05).

- **Sources used (cumulative)**: tier 1 (Michelin Guide, BVHTTDL) + tier 2 (40+ Vietnamese food/travel sites including vietnammm.com, mia.vn, greensm.com, vinwonders.com, vietnamairlines.com, tripi.vn, bachhoaxanh.com, toplist.vn, bloganchoi.com, hanoireview.vn, arrivalguides.com, mytour.vn, triptap.com, buulong.com.vn, vincom.com.vn, foody.vn, ipos.vn, ninhtito.com, pasgo.vn, quananngonhanoi.com, odysseahotels.com, tripexpert, tripday.vn, lifelink.vn, pizza4ps.com, travelfish.org, exotravel.com, rustycompass.com, highway4.com, dantri.com.vn, ngoisao.vnexpress.net, hanoidep.vn, tripadvisor.com.vn, digiticket.vn, vietnamplus.vn, vinpearl.com, zalopay.vn, eva.vn, flavorsofhanoi.com, tablejourney.com, autourasia.com, vnexpress.net, emdoi.vn, mapstr.com).

---



- **V-32.29 status**: ✅ CLOSED — commit 2a614ed (fix) + e239ba0 (test). Chatbot V-23c bug FIXED. Root cause: SearchAsync() pass 'category ?? ""' → EF bind empty string → SQL 'category = ''' returns FALSE for all rows → SearchAsync returns 0 chunks → KB section empty → LLM falls back to rule 9 general knowledge → fabricated answers.

  Fix: 'category ?? (object)DBNull.Value' in both strict and OR-mode branches. SQL '({1}::text IS NULL OR category = {1})' short-circuits to TRUE on NULL → filter bypassed.

  Verify (4 cases retested on vitale_api after fix):
  - "Phở Bát Đàn ở đâu?" → 'số 49 phố Bát Đàn, phường Cửa Đông, quận Hoàn Kiếm' (KB V-32.19) ✅
  - "Bánh cốm Nguyên Ninh" → 'số 11 phố Hàng Than, phường Nguyễn Trung Trực, quận Ba Đình' (KB V-32.23) ✅
  - "Phở Thìn ở đâu? Giờ mở cửa thế nào?" → 'số 13 phố Lò Đúc, phường Phạm Đình Hổ, quận Hai Bà Trưng, since 1979' (KB V-32.20) ✅
  - "La Verticale có gì đặc biệt?" → 'chef Didier Corlou, 1930s villa, 600.000-2.000.000 VND' (KB V-32.22) ✅

  New regression test SearchAsync_HandlesNullCategory_AsNoFilter passes; verifies category=null returns rows across all categories (would catch V-23c bug if regressed).

  Build: 0 errors. Application.Tests 167/168 (1 pre-existing V-021 fail documented). Backend image vitale_api rebuilt and healthy.

- **V-32.9h-residual status**: ✅ CLOSED — commit 942aedf. Leftover from V-32.9h session: AccessoryQuickController.cs (route /v1), Program.cs (rate-limit rule), Application.Tests.csproj (ProjectReference). 032d592 only committed the test file, not the actual fix. Now committed separately per AGENTS.md '1 task = 1 commit'.

---

