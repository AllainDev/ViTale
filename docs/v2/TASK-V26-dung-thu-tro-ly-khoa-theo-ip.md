# TASK-V26 — Dùng thử Trợ lý 3D không cần đăng nhập: 2 câu / IP, hết lượt thì phải quét QR

| Mục | Giá trị |
|---|---|
| Giai đoạn | 5 (bổ sung — chạy SAU V25) |
| Phụ thuộc | V25 (cần V10 `/me/dolls`, V11 luồng quét, V12 `ActiveDollContext`) |
| Effort | H |
| Xử lý | D14 (`03-BO-SUNG.md`), N-25 (chat không được chặn ở server) |

## 1. Hiện trạng (đã đọc code)
- `ChatController` `/chat/message`, `/chat/stream` chỉ cần có traveler (kể cả ẩn danh) — KHÔNG kiểm sở hữu búp bê. Việc chặn chỉ nằm ở frontend (`chatBlocked` trong `Canvas.tsx`) ⇒ gọi API trực tiếp là chat AI miễn phí, tốn tiền MiniMax (N-25).
- `/chat/stream` đặt header SSE ngay đầu hàm ⇒ mọi kiểm tra phải đặt TRƯỚC đoạn `Response.ContentType = "text/event-stream…"`.
- IP thật đã có sau `UseForwardedHeaders` (TASK-08) — đúng chỉ khi `TRUSTED_PROXIES` cấu hình đúng lúc deploy (F-020).

## 2. Mục tiêu (kiểm được)
1. Ai cũng mở được màn Trợ lý 3D. Khách thử thấy model mặc định + dòng "Còn N câu hỏi miễn phí".
2. Server đếm lượt theo IP (băm), atomic, đúng `GUEST_CHAT_LIMIT` (mặc định 2) trong `GUEST_CHAT_WINDOW_HOURS` (mặc định 720). Câu thứ 3 ⇒ 403 `GUEST_LIMIT_REACHED`.
3. Chủ búp bê (tài khoản đăng ký + ≥ 1 búp bê chưa thu hồi) không bị đếm.
4. AI lỗi (503) ⇒ hoàn lượt.
5. Hết lượt ⇒ lớp khoá mời quét QR/đăng nhập; quét + mở khoá xong (luồng V11) ⇒ chat tiếp không giới hạn.
6. Không lưu IP thô ở bất cứ đâu (DB, log).

## 3. Phạm vi file
TẠO
- `backend/Domain/Entities/GuestChatUsage.cs` (entity tối giản: `IpHash`, `Count`, `FirstAt`, `LastAt`)
- `backend/Application/Interfaces/Services/IChatQuotaService.cs`, `backend/Infrastructure/Services/ChatQuotaService.cs`
- `backend/Application/DTOs/Chat/ChatQuotaDto.cs`
- `backend/WebApi.IntegrationTests/GuestChatQuotaTests.cs`
- Migration `GuestChatUsage`
- `frontend/src/components/Chat/GuestQuotaBanner.tsx`, `frontend/src/components/Chat/GuestLockOverlay.tsx`
- `frontend/src/hooks/useChatQuota.ts` (+ `__tests__/useChatQuota.test.ts`)
SỬA
- `backend/Infrastructure/Persistence/ApplicationDbContext.cs`, `backend/WebApi/Program.cs` (DI)
- `backend/WebApi/Controllers/ChatController.cs` (kiểm/đếm/hoàn lượt ở 2 action + action mới `GET chat/quota`)
- `frontend/src/components/Canvas.tsx` (bỏ màn chặn sở hữu búp bê ở `assistant`; khối `chatBlocked`)
- `frontend/src/context/ChatContext.tsx` (bắt 403 `GUEST_LIMIT_REACHED` ⇒ phát sự kiện khoá; cập nhật quota sau mỗi câu)
- `frontend/src/components/Chat/CompanionPanel.tsx` (gắn banner + overlay), `CompanionInput.tsx` (disabled khi khoá)
- `frontend/src/components/AvatarRenderer.tsx` (CHỈ dòng `AVATAR_MODEL_URL`: ưu tiên `NEXT_PUBLIC_DEFAULT_MODEL_URL`, rồi mới `/models/nangtam.glb`)
- `frontend/src/lib/locales/vi.ts`, `en.ts` (nhóm `guest`; key `errors.GUEST_LIMIT_REACHED`)
- `.env.example` (4 biến của 03-BO-SUNG)
- `backend/WebApi.IntegrationTests/ViTaleApiFactory.cs` (đặt `GUEST_CHAT_LIMIT=1000` để test chat cũ không bị khoá)

## 4. Backend

### 4.1 `ChatQuotaService`
```csharp
public interface IChatQuotaService
{
    /// <summary>Chủ búp bê? (đăng ký + có token claimed chưa thu hồi)</summary>
    Task<bool> IsOwnerAsync(Guid travelerId, CancellationToken ct);
    /// <summary>Thử lấy 1 lượt cho IP. Trả (allowed, remaining, resetAt).</summary>
    Task<(bool Allowed, int Remaining, DateTime ResetAt)> TryConsumeAsync(string ip, CancellationToken ct);
    Task RefundAsync(string ip, CancellationToken ct);
    Task<(int Remaining, DateTime ResetAt)> PeekAsync(string ip, CancellationToken ct);
    int Limit { get; }
}
```
Triển khai (Infrastructure, dùng `ApplicationDbContext`):
- Đọc cấu hình qua `IConfiguration` (nhận cả biến môi trường): `Limit` = `GUEST_CHAT_LIMIT` (int > 0, mặc định 2); `Window` = `GUEST_CHAT_WINDOW_HOURS` (mặc định 720).
- `Hash(ip)` = `HMACSHA256(key, UTF8(ip))` hex; `key` = base64-decode `GUEST_IP_HASH_KEY` nếu có, không thì `STAFF_SECRET_KEY` (bắt buộc từ V04). IPv6: dùng nguyên chuỗi `/64` đầu (`string.Join(":", ip.Split(':').Take(4))`) để 1 máy không đổi IPv6 tạm thời mà lách được.
- `TryConsumeAsync` — MỘT câu SQL atomic (không đọc–rồi–ghi):
```sql
INSERT INTO guest_chat_usage (ip_hash, count, first_at, last_at)
VALUES ({hash}, 1, now(), now())
ON CONFLICT (ip_hash) DO UPDATE SET
  count    = CASE WHEN guest_chat_usage.first_at < now() - make_interval(hours => {windowHours}) THEN 1 ELSE guest_chat_usage.count + 1 END,
  first_at = CASE WHEN guest_chat_usage.first_at < now() - make_interval(hours => {windowHours}) THEN now() ELSE guest_chat_usage.first_at END,
  last_at  = now()
WHERE guest_chat_usage.first_at < now() - make_interval(hours => {windowHours}) OR guest_chat_usage.count < {limit}
RETURNING count, first_at;
```
  Chạy bằng `db.Database.SqlQuery<UsageRow>($"…")` (FormattableString ⇒ tham số hoá). Không có dòng trả về ⇒ hết lượt (đọc `first_at` để tính `resetAt`).
- `RefundAsync`: `UPDATE guest_chat_usage SET count = GREATEST(count - 1, 0) WHERE ip_hash = {hash}`.
- `IsOwnerAsync`: traveler `IsAnonymous == false` VÀ tồn tại doll_token `UserId == travelerId && RevokedAt == null && ClaimedAt != null`.
- Ghi chú `ponytail:` ở đầu class: "IP-based, khách cùng NAT chung lượt — tăng GUEST_CHAT_LIMIT nếu cần; chống bot tinh vi cần captcha (chưa làm)".

### 4.2 `ChatController`
Hàm dùng chung đặt đầu 2 action (TRƯỚC khi tạo session và TRƯỚC header SSE):
```csharp
private async Task<string?> GuardQuotaAsync(CancellationToken ct) // trả ip nếu đã tiêu 1 lượt khách, null nếu là chủ
{
    if (await _quota.IsOwnerAsync(CurrentTraveler.Id, ct)) return null;
    var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    var (allowed, _, resetAt) = await _quota.TryConsumeAsync(ip, ct);
    if (!allowed)
        throw new AppException("GUEST_LIMIT_REACHED", 403, "Free trial used up. Scan your doll's QR code to continue.",
            new { limit = _quota.Limit, resetAt });
    return ip;
}
```
- Gọi AI bị `AiServiceException` (hoặc stream lỗi trước khi gửi token đầu tiên) VÀ `guestIp != null` ⇒ `await _quota.RefundAsync(guestIp, CancellationToken.None)` rồi ném lại / xử lý như cũ.
- Action mới:
```csharp
[HttpGet("chat/quota")]
public async Task<IActionResult> Quota(CancellationToken ct)
{
    if (await _quota.IsOwnerAsync(CurrentTraveler.Id, ct)) return Ok(new ChatQuotaDto("owner", null, null, null));
    var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    var (remaining, resetAt) = await _quota.PeekAsync(ip, ct);
    return Ok(new ChatQuotaDto("guest", _quota.Limit, remaining, resetAt));
}
```
  `ChatQuotaDto(string Mode, int? Limit, int? Remaining, DateTime? ResetAt)`.
- `CurrentTraveler` hiện có thể là traveler ẩn danh — giữ nguyên (AnonymousIdentityMiddleware tạo sẵn).
- KHÔNG log IP thô; log `"Guest quota reached"` kèm 8 ký tự đầu hash.

### 4.3 Dọn dẹp
`MaintenanceCleanupService.RunOnceAsync` (V01): thêm xoá `guest_chat_usage` có `last_at < now - (window + 7 ngày)`.

## 5. Frontend
- `useChatQuota()`: gọi `GET /chat/quota` khi vào màn assistant và sau mỗi câu trả lời xong; trả `{ mode, remaining, limit, resetAt, locked, refresh }`; `locked = mode === 'guest' && remaining === 0`.
  Lắng nghe sự kiện `window` `vitale:guest-locked` (ChatContext phát khi nhận 403 `GUEST_LIMIT_REACHED`) ⇒ `locked = true`.
- `Canvas.tsx`: màn `assistant` LUÔN render `CompanionPanel` (bỏ nhánh màn chặn + effect `chatBlocked`; giữ code QRScanner).
  `ActiveDollContext` (V12) ở trạng thái `'none'` ⇒ dùng model mặc định (đã có fallback).
- `GuestQuotaBanner` (mode guest, chưa khoá): dải kính nhỏ trên ô nhập: `format(t.guest.remaining, { n: remaining })` + link "Mở khoá không giới hạn" (mở QRScanner).
- `GuestLockOverlay` (khoá): phủ khung chat (không phủ model 3D), `glass-strong rounded-3xl`, ảnh thiệp/QR minh hoạ (`/images/dolls/nang-tam/nang-tam-trong-hop.webp`), tiêu đề `t.guest.lockedTitle`, mô tả `t.guest.lockedBody`,
  nút chính "Quét QR trên thiệp" (mở QRScanner; chưa đăng nhập thì sau khi quét luồng V11 tự đưa đi đăng nhập), nút phụ "Đăng nhập" (nếu chưa), link "Mua búp bê" (→ `?screen=collections`). `CompanionInput` disabled + placeholder `t.guest.inputLocked`.
- Sau khi mở khoá thành công (V11 điều hướng lại `?screen=assistant`), `useChatQuota` gọi lại ⇒ `mode: owner` ⇒ ẩn banner/overlay.
- Bản dịch `guest`: `remaining` "Còn {n} câu hỏi miễn phí"/"{n} free questions left" · `unlockUnlimited` "Mở khoá không giới hạn"/"Unlock unlimited chat" ·
  `lockedTitle` "Bạn đã dùng hết lượt thử"/"You've used your free questions" · `lockedBody` "Quét mã QR trên thiệp trong hộp búp bê để trò chuyện không giới hạn với nàng."/"Scan the QR code on the story card inside your doll's box to chat without limits." ·
  `scanCard` "Quét QR trên thiệp"/"Scan the card's QR code" · `buyDoll` "Xem búp bê"/"See the dolls" · `inputLocked` "Quét QR để tiếp tục trò chuyện"/"Scan your QR code to keep chatting". `errors.GUEST_LIMIT_REACHED` = `lockedTitle`.

## 6. Test
Integration `GuestChatQuotaTests` (thay chat provider bằng fake trả câu cố định — làm như test chat hiện có; nếu chưa có, `ConfigureTestServices` thay `IChatProvider`):
1. `Anonymous_TwoMessagesOk_ThirdBlocked` — 2 lần `/chat/message` 200, lần 3 403 `GUEST_LIMIT_REACHED` có `details.limit = 2`.
2. `NewCookieSameIp_StillBlocked` — client mới (không cookie) cùng IP test ⇒ vẫn 403.
3. `Stream_Blocked_ReturnsJsonNotSse` — `/chat/stream` lần 3 ⇒ 403, `Content-Type` là JSON.
4. `Owner_NotCounted` — user đăng ký + claim 1 token (helper V10) ⇒ 5 câu đều 200, `/chat/quota` `mode=owner`.
5. `AiFailure_RefundsQuota` — fake provider ném `AiServiceException` ở câu 1 ⇒ 503; `/chat/quota` vẫn `remaining = 2`.
6. `WindowExpired_Resets` — `UPDATE guest_chat_usage SET first_at = now() - interval '31 days'` ⇒ chat lại được.
7. `Concurrent_DoesNotExceedLimit` — 5 request song song cùng IP ⇒ đúng 2 cái 200.
8. `NoRawIpStored` — `SELECT ip_hash FROM guest_chat_usage` không chứa `127.0.0.1` / `::1`, độ dài 64.
Frontend `useChatQuota.test.ts`: guest remaining 0 ⇒ `locked`; sự kiện `vitale:guest-locked` ⇒ `locked`; owner ⇒ không khoá.
Lưu ý: test dùng chung IP với các test chat cũ ⇒ đặt `GUEST_CHAT_LIMIT=1000` trong `ViTaleApiFactory` cho test khác, và trong file này dựng factory con `WithWebHostBuilder` + `Environment.SetEnvironmentVariable` KHÔNG an toàn song song — thay vào đó cho `ChatQuotaService` đọc limit qua `IConfiguration` (`builder.Configuration["GUEST_CHAT_LIMIT"]`) để factory con `UseSetting("GUEST_CHAT_LIMIT","2")` được.

## 7. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| backend build + `dotnet test WebApi.IntegrationTests` | PASS |
| frontend tsc/lint/test/build | PASS |
| Trình duyệt ẩn danh, chưa đăng nhập ⇒ Trợ lý 3D | thấy "Còn 2 câu hỏi miễn phí", hỏi 2 câu, câu 3 bị khoá với lớp mời quét QR |
| Xoá cookie, mở trình duyệt khác cùng máy | vẫn khoá |
| Đăng nhập dev@vitale.vn (có búp bê) | không banner, chat không giới hạn |
| `curl` 3 lần `/api/v1/chat/message` | lần 3 ⇒ 403 |

## 8. Commit
`feat(assistant): V26 dùng thử Trợ lý 3D 2 câu/IP không cần đăng nhập, chặn ở server, mở khoá bằng QR`
