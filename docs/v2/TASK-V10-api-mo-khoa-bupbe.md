# TASK-V10 — Backend: mở khoá búp bê bằng QR, `/me/dolls`, búp bê đang chọn

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 |
| Phụ thuộc | V07 |
| Effort | M |
| Xử lý | D5, D6 (backend), N-03, F-019 |

## 1. Mục tiêu (kiểm được)
1. `POST /api/v1/me/dolls/claim`, `GET /api/v1/me/dolls`, `PUT /api/v1/me/active-doll` đúng 01-CONTRACTS mục D, mã lỗi đúng A.1.
2. Một nơi duy nhất chứa logic mở khoá (`DollOwnershipService`). Xoá `POST /gamification/claim-doll`, `CheckinService.ClaimDollAsync` và DTO thừa.
3. Khách ẩn danh gọi claim ⇒ 401 `LOGIN_REQUIRED` (KHÔNG mở khoá vào phiên ẩn danh).
4. Quét lại mã của chính mình ⇒ 200 `alreadyOwned: true` (idempotent). Hai request song song cùng mã ⇒ một bên thành công, bên kia nhận `alreadyOwned` (cùng người) hoặc `TOKEN_CLAIMED_BY_OTHER` (khác người), không 500.
5. Mở khoá xong ⇒ búp bê đó thành `travelers.active_doll_id`.
6. F-019: rate limiter phân vùng theo traveler cả khi đã đăng nhập; claim giới hạn 10/phút/người.

## 2. Phạm vi file
TẠO
- `backend/Application/Interfaces/Services/IDollOwnershipService.cs`
- `backend/Application/DTOs/Dolls/OwnedDollDtos.cs` (`OwnedDollDto`, `OwnedDollModelDto`, `ClaimDollRequest`, `ClaimDollResponse`, `MyDollsResponse`, `SetActiveDollRequest`)
- `backend/Infrastructure/Services/DollOwnershipService.cs`
- `backend/WebApi/Controllers/MeController.cs`
- `backend/WebApi.IntegrationTests/DollClaimTests.cs`
- Migration `TravelerActiveDoll`
SỬA
- `backend/Domain/Entities/Traveler.cs` (+ `ActiveDollId`, `SetActiveDoll(Guid?)`)
- `backend/Infrastructure/Persistence/ApplicationDbContext.cs` (cột `active_doll_id`, FK products SetNull)
- `backend/Application/Interfaces/Services/ITokenService.cs` + `TokenService.cs` (+ `bool HasValidSignature(string token)` công khai, gọi `TryVerifySignature` có sẵn)
- `backend/WebApi/Controllers/GamificationController.cs` (xoá action `ClaimDoll` và `using` thừa)
- `backend/Application/Services/CheckinService.cs`, `ICheckinService.cs` (xoá `ClaimDollAsync` + record kết quả nếu không còn ai dùng)
- `backend/Application.Tests/Services/CheckinServiceTests.cs` (xoá test của `ClaimDollAsync` nếu có)
- `backend/WebApi/Program.cs` (DI, thứ tự `UseAuthentication`, rate limit)
- `frontend/src/lib/api.ts` (`claimDoll` → endpoint mới + kiểu mới), `frontend/src/components/Canvas.tsx` (CHỈ khối `onScanSuccess` của QRScanner) — để site không gãy trước V11
XOÁ: `Application/DTOs/Gamification/GamificationClaimDollRequest.cs`, `Application/DTOs/Checkins/GamificationClaimDollResult.cs` (sau khi grep không còn dùng)

## 3. Các bước

### 3.1 DTO (khớp contract — tên trường camelCase khi serialize)
```csharp
namespace Application.DTOs.Dolls;
public sealed record OwnedDollModelDto(string Url, double Scale, double PositionY);
public sealed record OwnedDollDto(Guid ProductId, string? Slug, string NameEn, string? NameVi, string? CoverImageUrl, DateTime ClaimedAt, OwnedDollModelDto? Model);
public sealed record ClaimDollRequest(string Token);
public sealed record ClaimDollResponse(bool AlreadyOwned, OwnedDollDto Doll, int RetroactiveBonusXp);
public sealed record MyDollsResponse(Guid? ActiveDollId, IReadOnlyList<OwnedDollDto> Dolls);
public sealed record SetActiveDollRequest(Guid ProductId);
```
`Model` null chỉ xảy ra với búp bê sở hữu từ trước mà model bị gỡ (hiếm) — frontend dùng model mặc định.

### 3.2 Interface
```csharp
public interface IDollOwnershipService
{
    Task<ClaimDollResponse> ClaimAsync(Guid travelerId, string rawToken, CancellationToken ct);
    Task<MyDollsResponse> GetMineAsync(Guid travelerId, CancellationToken ct);
    Task SetActiveAsync(Guid travelerId, Guid productId, CancellationToken ct);
}
```

### 3.3 `DollOwnershipService` (Infrastructure — adapter dùng EF trực tiếp như `TokenService`, xem F-002)
Phụ thuộc: `ApplicationDbContext`, `ITokenService`, `IGamificationService`, `ILogger`.
**ClaimAsync** — đúng thứ tự:
```
1. token = (rawToken ?? "").Trim().ToUpperInvariant()
   token rỗng, dài > 128, hoặc !_tokens.HasValidSignature(token) ⇒ throw AppException("TOKEN_INVALID", 400, "Invalid QR code.")
2. entity = db.DollTokens.Include(t => t.Doll).ThenInclude(p => p!.Model).Include(t => t.Doll).ThenInclude(p => p!.Images)
          .FirstOrDefaultAsync(t => t.Token == token)            null ⇒ TOKEN_INVALID (KHÔNG nói "không tồn tại" — chống dò)
3. now = UtcNow; switch entity.StatusAt(now):
     Revoked  ⇒ AppException("TOKEN_REVOKED", 410, ...)
     Claimed  ⇒ entity.UserId == travelerId ? (đặt active, save, return AlreadyOwned=true, bonus 0) : AppException("TOKEN_CLAIMED_BY_OTHER", 409, ...)
     Expired  ⇒ AppException("TOKEN_EXPIRED", 410, ...)
4. doll = entity.Doll; model = doll.Model
   model == null || model.IsDeleted || !model.HasFile ⇒ AppException("DOLL_NOT_READY", 409, ...)  (KHÔNG claim)
5. entity.Claim(travelerId); traveler.SetActiveDoll(doll.Id)
   try SaveChanges
   catch DbUpdateConcurrencyException:
       db.ChangeTracker.Clear(); đọc lại token (AsNoTracking)
       nếu UserId == travelerId ⇒ trả AlreadyOwned=true; ngược lại ⇒ TOKEN_CLAIMED_BY_OTHER
6. Thưởng hồi tố (giữ hành vi cũ của GamificationController.ClaimDoll):
   stamp = UserStamps của traveler JOIN Checkpoints where (checkpoint.RegionId != null && checkpoint.RegionId == doll.RegionId) || checkpoint.Region == doll.Region,
           và !stamp.HasDollBonus — lấy 1 cái
   có ⇒ bonus = await _gamification.AwardDollBonusXpAsync(travelerId, stamp.CheckpointId, ct)
7. log Information "Doll {ProductId} claimed by traveler {TravelerId}" (KHÔNG log chuỗi token)
8. return new ClaimDollResponse(false, Map(entity, doll), bonus)
```
`traveler` lấy bằng `db.Travelers.FirstAsync(t => t.Id == travelerId)`.
`Map`: `NameEn = doll.Name`, `NameVi = doll.NameVi`, `CoverImageUrl = doll.Images.OrderBy(i => i.SortOrder).Select(i => i.Url).FirstOrDefault() ?? doll.ImageUrl`,
`Model = model is { IsDeleted: false, HasFile: true } ? new(model.ModelUrl, model.ModelScale, model.ModelPositionY) : null`, `ClaimedAt = entity.ClaimedAt!.Value`.

**GetMineAsync**: token `UserId == travelerId && RevokedAt == null && ClaimedAt != null`, include như trên; nhóm theo `DollId`, lấy `ClaimedAt` sớm nhất; sắp `ClaimedAt` tăng dần.
`ActiveDollId`: traveler.ActiveDollId nếu nằm trong danh sách, ngược lại `dolls.LastOrDefault()?.ProductId` (búp bê mở khoá gần nhất).
**SetActiveAsync**: không sở hữu (theo điều kiện trên) ⇒ `AppException("DOLL_NOT_OWNED", 403, ...)`; `traveler.SetActiveDoll(productId)`; save.

### 3.4 `MeController` — `[Route("api/v1/me")]`, kế thừa `BaseController`
```csharp
private async Task<Guid> RequireRegisteredTravelerAsync()
{
    var t = await GetCurrentTravelerAsync();   // ném UnauthorizedException nếu không có gì
    if (!t.IsRegistered) throw new AppException("LOGIN_REQUIRED", 401, "Sign in to unlock dolls.");
    return t.Id;
}
[HttpPost("dolls/claim")] → Ok(await _svc.ClaimAsync(id, req.Token, ct))
[HttpGet("dolls")]        → Ok(await _svc.GetMineAsync(id, ct))
[HttpPut("active-doll")]  → await _svc.SetActiveAsync(...); return NoContent();
```
Nếu `GetCurrentTravelerAsync` ném `UnauthorizedException` (không cookie nào) ⇒ cũng phải trả `LOGIN_REQUIRED`: bọc `try { … } catch (UnauthorizedException) { throw new AppException("LOGIN_REQUIRED", 401, …); }` trong helper.

### 3.5 `Traveler`
```csharp
public Guid? ActiveDollId { get; private set; }
public void SetActiveDoll(Guid? productId) => ActiveDollId = productId;
```
DbContext: `e.Property(x => x.ActiveDollId).HasColumnName("active_doll_id");` + `e.HasOne<Product>().WithMany().HasForeignKey(x => x.ActiveDollId).OnDelete(DeleteBehavior.SetNull);`
Migration: `dotnet ef migrations add TravelerActiveDoll …` (chỉ 1 cột + FK + index).

### 3.6 Program.cs
- DI: `builder.Services.AddScoped<IDollOwnershipService, DollOwnershipService>();`
- F-019: chuyển `app.UseAuthentication();` lên NGAY TRƯỚC `app.UseRateLimiter();` (giữ `UseAuthorization()` ở chỗ cũ). Trong `GlobalLimiter`:
```csharp
var travelerKey = ctx.User.FindFirst("tid")?.Value ?? traveler?.Id.ToString();
```
  và điều kiện chat 30/phút: `(traveler?.IsRegistered == true || ctx.User.FindFirst("tid") != null)`.
- Thêm luật: `("/api/v1/me/dolls/claim", false, 10, 60),`

### 3.7 Frontend tối thiểu (để site không gãy trước V11)
`api.ts`:
```ts
export interface OwnedDoll { productId: string; slug: string | null; nameEn: string; nameVi: string | null; coverImageUrl: string | null; claimedAt: string; model: { url: string; scale: number; positionY: number } | null }
export interface ClaimDollResponse { alreadyOwned: boolean; doll: OwnedDoll; retroactiveBonusXp: number }
export const dollsApi = {
  claim: (token: string) => request<ClaimDollResponse>('/me/dolls/claim', { method: 'POST', body: JSON.stringify({ token }) }),
  mine: () => request<{ activeDollId: string | null; dolls: OwnedDoll[] }>('/me/dolls', { cache: 'no-store' }),
  setActive: (productId: string) => request<void>('/me/active-doll', { method: 'PUT', body: JSON.stringify({ productId }) }),
};
```
`request<T>` hiện luôn `res.json()` — với 204 sẽ lỗi: thêm `if (res.status === 204) return undefined as T;` trước `return res.json()`.
Xoá `gamificationApi.claimDoll` và kiểu `ClaimDollResult` cũ (grep chỗ dùng). Canvas `onScanSuccess`: gọi `dollsApi.claim(code)`; thành công ⇒ toast dùng `res.doll.nameEn/nameVi` theo ngôn ngữ và `res.retroactiveBonusXp`; `setChatBlocked(false)`. (V11 sẽ thay hẳn khối này.)

## 4. Test `DollClaimTests` (integration)
Dữ liệu: product Doll + model có file + 3 token sinh qua `ITokenService.GenerateTokensAsync` (lấy từ `factory.Services` scope).
Đăng ký user thật qua helper đang có trong `AuthFlowTests` (`RegisterVerifiedAsync` hoặc tương đương — đọc file để dùng lại; nếu là private thì chép thành helper nội bộ test).
1. `Anonymous_Claim_Returns401_LOGIN_REQUIRED` (client cookie mới, chưa đăng nhập).
2. `Claim_Ok_SetsActiveDoll` → 200, `alreadyOwned=false`, `doll.model.url` đúng; `GET /me/dolls` có 1 búp bê, `activeDollId` = productId.
3. `Claim_Again_SameUser_IsIdempotent` → 200 `alreadyOwned=true`.
4. `Claim_OtherUser_Returns409`.
5. `Claim_Lowercase_Works` (token `.ToLowerInvariant()`).
6. `Claim_BadSignature_Returns400_TOKEN_INVALID` (đổi ký tự cuối).
7. `Claim_Revoked_Returns410`.
8. `Claim_DollWithoutModelFile_Returns409_DOLL_NOT_READY` và token vẫn `Available`.
9. `Claim_Parallel_NoServerError` — 2 client cùng user `Task.WhenAll` 2 claim → cả hai 200, đúng một cái `alreadyOwned=false`.
10. `SetActive_NotOwned_Returns403`.
11. `OldEndpoint_IsGone` — POST `/api/v1/gamification/claim-doll` → 404.
12. Hồi quy: `DemoAccountTests` xanh (dev@vitale.vn `GET /me/dolls` có ≥ 1 búp bê).

## 5. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `cd backend && dotnet build backend.slnx && dotnet test backend.slnx` | 0 error; fail ≤ mốc |
| `grep -rn "claim-doll\|ClaimDollAsync" backend frontend/src --include=*.cs --include=*.ts --include=*.tsx \| grep -v obj` | rỗng |
| `cd frontend && npx tsc --noEmit && npm test` | PASS |

## 6. Commit
`feat(dolls): V10 API mở khoá búp bê bằng QR (/me/dolls), búp bê đang chọn, gỡ endpoint claim cũ, rate limit theo user`

## 7. Bẫy thường gặp
- `DollToken.RowVersion` là concurrency token ⇒ 2 claim song song: một cái ném `DbUpdateConcurrencyException` — phải bắt như 3.3 bước 5.
- Đừng mở khoá rồi mới kiểm model (bước 4 phải trước bước 5).
- Không trả chuỗi token trong response/log.
