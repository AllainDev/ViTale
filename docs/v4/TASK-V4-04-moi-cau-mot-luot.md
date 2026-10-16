# TASK-V4-04 — Mỗi câu hỏi trừ đúng 1 lượt chat

| Mục | Giá trị |
|---|---|
| Giai đoạn | 1 |
| Phụ thuộc | — |
| Effort | M |
| Xử lý | C1 (chủ dự án báo "giới hạn xuống còn 3 câu") |
| Skill | `backend-patterns`, `csharp-testing`, `postgres-patterns` |

## 1. Mục tiêu (kiểm được) — quyết định F11 (14/10), thay quyết định 12/10 "mỗi câu ≥ 1 lượt"
1. Lượt = **số câu hỏi gửi thành công** trong cửa sổ 24 giờ. Không quy đổi token.
2. Tài khoản thường (`CHAT_MEMBER_DAILY_LIMIT`, mặc định 5): câu thứ 6 bị chặn `403 CHAT_DAILY_LIMIT_REACHED` (giữ nguyên mã lỗi, `message`, `details`). Premium/chủ búp bê dùng `CHAT_PREMIUM_DAILY_LIMIT`, đếm cùng cách.
3. Câu lỗi (provider lỗi / khách huỷ trước khi có chữ) ⇒ trả lại 1 lượt (giữ hành vi `RefundAsync`).
4. Token vẫn ghi: `chat_quota_usage.tokens_used` (thống kê) và ngân sách toàn hệ thống `chat_daily_usage` (`CHAT_GLOBAL_DAILY_TOKENS`) — không đổi.
5. Đồng hồ lượt trên giao diện: hỏi 1 câu dài ⇒ "1 / 5".

## 2. Hiện trạng (đã xác minh)
- `backend/Infrastructure/Services/ChatQuotaService.cs`:
  - `BeginAsync`: `_quota.TryReserveAsync(traveler.Id, _tokensPerQuestion, limit * _tokensPerQuestion, now, _window, ct)`.
  - `RecordTokensAsync`: `if (tokens > ticket.ReservedTokens) await _quota.AdjustAsync(ticket.TravelerId, tokens - ticket.ReservedTokens, 0, ct);` + ngân sách toàn hệ thống.
  - `RefundAsync`: `AdjustAsync(traveler, -ReservedTokens, -1)`.
  - `Compute`: `remaining = ceil((limit × tokensPerQuestion − TokensUsed) / tokensPerQuestion)` ⇒ câu dài trừ 2–3 lượt.
  - Chú thích đầu file dòng ~15–17 mô tả cách cũ.
- `backend/Infrastructure/Repositories/ChatQuotaUsageRepository.cs` `TryReserveAsync(Guid travelerId, int reserveTokens, int limitTokens, …)`: `INSERT … ON CONFLICT … WHERE window hết hạn OR tokens_used < {limitTokens} RETURNING window_started_at`; tăng `daily_count` + `tokens_used`. Có chú thích `ponytail:` về "câu cuối có thể vượt".
- `MiniMaxChatProvider` ép `max_tokens ≥ 1200`; lịch sử 6 tin ⇒ 1 lượt hỏi dễ > 10.000 token.
- FE `QuotaIndicator.tsx` hiện `{used} / {limit}` từ `GET /api/v1/chat/quota`.

## 3. Phạm vi file
`backend/Infrastructure/Services/ChatQuotaService.cs`, `backend/Infrastructure/Repositories/ChatQuotaUsageRepository.cs`, interface `IChatQuotaUsageRepository` (tìm bằng `grep -rn "interface IChatQuotaUsageRepository" backend`), `.env.example` (chỉ chú thích `CHAT_TOKENS_PER_QUESTION`), test BE mới `backend/WebApi.IntegrationTests/ChatQuotaPerQuestionTests.cs`, `docs/v4/PROGRESS.md`.

## 4. Các bước
1. Repository: đổi tham số `limitTokens` → `limitQuestions`; điều kiện `OR chat_quota_usage.tokens_used < {limitTokens}` → `OR chat_quota_usage.daily_count < {limitQuestions}`. Giữ 2 điều kiện cửa sổ hết hạn và phần `INSERT`. Xoá chú thích `ponytail:` cũ. Cập nhật interface.
2. `BeginAsync`: đối số thứ 3 = `limit` (số câu).
3. `RecordTokensAsync`: thay khối `if (tokens > ticket.ReservedTokens) …` bằng `if (tokens != ticket.ReservedTokens) await _quota.AdjustAsync(ticket.TravelerId, tokens - ticket.ReservedTokens, 0, ct);` (chỉ để `tokens_used` đúng số thật cho thống kê; `daily_count` không đổi). Giữ dòng ngân sách toàn hệ thống.
4. `Compute(usage, limit, now)`: cửa sổ trống/hết hạn ⇒ `(limit, 0, null)` như cũ; còn lại `used = Math.Min(limit, usage.DailyCount)`, `remaining = limit - used`, `resetAt` như cũ.
5. Sửa chú thích đầu `ChatQuotaService.cs` cho đúng quy tắc mới; `.env.example`: chú thích `CHAT_TOKENS_PER_QUESTION` = "mức giữ chỗ cho thống kê token, không quyết định số lượt".
6. Không sửa `docs/v3/00-DECISIONS.md` (tài liệu cũ giữ nguyên).

## 5. Test (`ChatQuotaPerQuestionTests.cs`, `[Collection("api")]`, lấy `IChatQuotaService` từ `_factory.Services`, tài khoản đã xác minh không búp bê — mẫu tạo tài khoản ở `AvatarTests.MemberAsync`)
1. 5 lần `BeginAsync` + `RecordTokensAsync(ticket, 15000)` ⇒ lần 6 ném `AppException` mã `CHAT_DAILY_LIMIT_REACHED`.
2. Sau 1 lần ⇒ `GetStatusAsync` trả `Remaining = 4`, `Used = 1`.
3. `BeginAsync` rồi `RefundAsync` ⇒ `Remaining` vẫn 5.
4. Đặt `window_started_at` lùi 25 giờ (SQL qua `_factory.WithDbAsync`) ⇒ `Remaining = 5`.
5. Tài khoản có búp bê (tạo `DollToken` đã claim như `DollClaimTests`) ⇒ `Limit = CHAT_PREMIUM_DAILY_LIMIT`, đếm theo câu.
6. Chạy lại bộ test chat hiện có (`ChatLimitsTests`) — phải PASS; test nào khẳng định "câu dài trừ nhiều lượt" ⇒ DỪNG, ghi FINDINGS, hỏi chủ dự án (không tự sửa assertion).

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~ChatQuota\|FullyQualifiedName~ChatLimits"` | PASS |
| `scripts/verify.ps1` | PASS |
| Tay: tài khoản thường hỏi 1 câu dài | Đồng hồ "1 / 5" |

## 7. Việc chủ dự án làm tay
Deploy BE. Kiểm biến thật: `gcloud run services describe vitale-api --region asia-southeast1 --format=yaml | grep -A1 "name: CHAT_"` ⇒ `CHAT_MEMBER_DAILY_LIMIT` phải là `5` (khác ⇒ báo).

## 8. Commit
`fix(chat): V4-04 mỗi câu hỏi trừ đúng 1 lượt, token chỉ để thống kê và ngân sách`
