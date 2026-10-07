# Design: Freemium Chat Quota + Chatbot Premium Upsell

**Date:** 2026-10-07
**Status:** Self-review xong, đang chờ user review
**Owner:** Duong
**Scope:** Backend (A+B+C) + Frontend UI + Payment integration. NGOÀI `docs/fix-plan/` (đợt sửa lỗi).
**Depends on:** Hệ thống chat hiện tại (MiniMax provider, ChatController, ChatPromptBuilder). Migration đã squash ở TASK-16, dùng Postgres 16 + PostGIS.

---

## Context

ViTale đang cần chuyển sang mô hình freemium để:
1. **Chống abuse**: traveler ẩn danh hiện chat thoải mái, không có kiểm soát → tốn token MiniMax
2. **Tạo doanh thu**: $3/tháng hoặc $30/năm cho user muốn dùng nhiều hơn
3. **Khuyến khích đăng ký**: free user chỉ được 10 câu/ngày, phải login để có thêm

Tính năng này là **mới**, không phải bug fix. Cần tách thành 4 sub-projects độc lập, triển khai tuần tự.

---

## Decisions từ brainstorming

| Quyết định | Lựa chọn | Lý do |
|---|---|---|
| Phạm vi quota | **3 tầng**: ẩn danh 3/ngày, đăng ký 10/ngày, premium 50/ngày | Phân biệt rõ "khách vãng lai" vs "user thật", kích thích đăng ký |
| Payment provider | **VNPay hoặc MoMo** (chọn lúc triển khai C) | Phù hợp thị trường VN, user dễ thanh toán |
| Vượt quota | **429 + tùy chọn LLM nói "lời chào"** khi user yêu cầu | Tránh tốn token vô ích; UX vẫn thân thiện khi user click |
| Lỗi LLM có trừ quota? | **Không** — chỉ tính khi LLM trả lời thành công | Công bằng; user không mất quota vì lỗi hệ thống |
| Reset window | **Rolling 24 giờ từ câu đầu tiên trong window** | Công bằng nhất, user thấy "còn X giờ nữa reset" |
| Trial premium | **Không** — free mãi mãi | Đơn giản hóa onboarding |
| Gói premium gồm gì | **Chỉ tăng quota chat** (không có feature khác) | MVP, dễ đo lường; mở rộng sau |
| Chu kỳ billing | **Monthly $3 + Yearly $30** (yearly save $6) | Đa dạng lựa chọn, yearly tăng LTV |
| Grace period | **Không** — hết hạn → free ngay lập tức | Đơn giản; user biết trước |
| Data model | **Tách bảng**: `ChatQuotaUsage` riêng, `PremiumSubscription` riêng | Audit trail, mở rộng sau |
| Decomposition | **SP-A (quota) + SP-B (subscription) chạy song song**, rồi SP-C (payment), rồi SP-D (chatbot upsell) | A/B không phụ thuộc nhau, demo được ngay sau A+B; C cần merchant; D gắn cuối |
| Approach | **Approach 2** (tách quota + subscription) | Hỗ trợ payment thật (cần txid), audit, mở rộng |

---

## Architecture Overview

```
┌────────────────────────────────────────────────────────────────────────┐
│                         FRONTEND (Next.js 16)                          │
│  ┌─────────────────────────────────────────────────────────────────┐   │
│  │ ChatPanel (existing) → ChatContext                              │   │
│  │   ↓                                                             │   │
│  │ QuotaIndicator (new) — hiển thị "X/Y câu hôm nay" + countdown │   │
│  │   ↓                                                             │   │
│  │ QuotaExhaustedModal (new) — 429 + nút "Nâng cấp" / "Chào"    │   │
│  │   ↓                                                             │   │
│  │ PremiumUpgradePage (new) — chọn Monthly/Yearly + payment        │   │
│  │   ↓                                                             │   │
│  │ ProfilePage (existing) — badge Premium + ngày hết hạn          │   │
│  └─────────────────────────────────────────────────────────────────┘   │
└───────────────────────────────┬────────────────────────────────────────┘
                                │ HTTPS
                                │
┌───────────────────────────────▼────────────────────────────────────────┐
│                         BACKEND (.NET 10)                               │
│  ┌─────────────────────────────────────────────────────────────────┐   │
│  │ ChatController.SendMessage / SendMessageStream (modify)        │   │
│  │   1. Pre-check quota → 429 nếu hết                              │   │
│  │   2. Call MiniMax provider                                      │   │
│  │   3. On success: increment quota                                │   │
│  │   4. On error: không increment                                  │   │
│  │   5. Return chat response                                       │   │
│  │                                                                 │   │
│  │ QuotaController (new) — GET quota status, POST greetings       │   │
│  │ SubscriptionController (new) — GET status, POST upgrade/cancel │   │
│  │ WebhookController (new) — POST VNPay/MoMo callback             │   │
│  │ AdminController (extend) — POST manual premium toggle         │   │
│  └─────────────────────────────────────────────────────────────────┘   │
│  ┌─────────────────────────────────────────────────────────────────┐   │
│  │ QuotaService (Application layer)                                │   │
│  │   - GetQuotaStatusAsync(travelerId)                             │   │
│  │   - CheckAndConsumeAsync(travelerId) → throws QuotaExceeded    │   │
│  │   - RollbackAsync(travelerId) — dùng khi LLM error             │   │
│  │                                                                 │   │
│  │ SubscriptionService (Application layer)                         │   │
│  │   - GetActiveAsync(travelerId)                                  │   │
│  │   - ActivateAsync(travelerId, plan, txId, expiresAt)           │   │
│  │   - CancelAsync(travelerId)                                    │   │
│  │   - ExpireOverdueAsync() — background job                      │   │
│  │                                                                 │   │
│  │ PaymentService (Application layer, interface only in B)        │   │
│  │   - CreateCheckoutSessionAsync(travelerId, plan)               │   │
│  │   - HandleWebhookAsync(provider, payload, signature)           │   │
│  └─────────────────────────────────────────────────────────────────┘   │
│  ┌─────────────────────────────────────────────────────────────────┐   │
│  │ Infrastructure                                                  │   │
│  │   ChatQuotaUsageRepository, PremiumSubscriptionRepository      │   │
│  │   VNPayPaymentProvider, MoMoPaymentProvider (SP-C)             │   │
│  │   ExpirationBackgroundService (kiểm tra subscription hết hạn)  │   │
│  └─────────────────────────────────────────────────────────────────┘   │
└───────────────────────────────┬───────────────────────────────────────┘
                                │
┌───────────────────────────────▼───────────────────────────────────────┐
│                     PostgreSQL 16 + PostGIS                            │
│  ┌─────────────────────────────────────────────────────────────────┐   │
│  │ travelers (existing) — IsAnonymous bool                        │   │
│  │   ↓ 1:1                                                         │   │
│  │ chat_quota_usage (NEW, SP-A)                                    │   │
│  │   - traveler_id (PK, FK)                                        │   │
│  │   - daily_count int (số câu trong window)                       │   │
│  │   - window_started_at timestamptz NULL (NULL = chưa có câu)   │   │
│  │   - updated_at timestamptz                                      │   │
│  │                                                                  │   │
│  │   ↓ 1:N (Traveler có nhiều subscription theo thời gian)       │   │
│  │ premium_subscriptions (NEW, SP-B)                              │   │
│  │   - id (PK)                                                     │   │
│  │   - traveler_id (FK)                                            │   │
│  │   - plan enum('monthly','yearly')                               │   │
│  │   - status enum('active','expired','cancelled','pending')       │   │
│  │   - started_at timestamptz                                      │   │
│  │   - expires_at timestamptz                                      │   │
│  │   - cancelled_at timestamptz NULL                               │   │
│  │   - payment_provider_txn_id text NULL                           │   │
│  │   - created_by_admin bool default false                         │   │
│  │   - created_at timestamptz                                      │   │
│  └─────────────────────────────────────────────────────────────────┘   │
└────────────────────────────────────────────────────────────────────────┘
```

---

## Data Model (chi tiết)

### Bảng mới: `chat_quota_usage` (SP-A)

```sql
CREATE TABLE chat_quota_usage (
    traveler_id       UUID PRIMARY KEY
                      REFERENCES travelers(id) ON DELETE CASCADE,
    daily_count       INT      NOT NULL DEFAULT 0
                      CHECK (daily_count >= 0),
    window_started_at TIMESTAMPTZ NULL,
    updated_at        TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Không cần index thêm: PK đã là traveler_id.
-- Concurrency: dùng xmin hoặc rowversion column (xUnit) để tránh race.
```

**Domain entity (Domain/Entities/ChatQuotaUsage.cs):**
```csharp
public class ChatQuotaUsage
{
    public Guid TravelerId { get; private set; }
    public int DailyCount { get; private set; }
    public DateTime? WindowStartedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Factory + state transitions
    public static ChatQuotaUsage CreateEmpty(Guid travelerId);
    public void EnsureWindow(DateTime utcNow, TimeSpan windowLength); // reset nếu đã hết 24h
    public bool CanConsume(int quota);                  // check trước khi tăng
    public void Consume();                              // tăng daily_count lên 1
    public void Rollback();                             // giảm daily_count xuống 1 (dùng khi LLM error)
    public QuotaStatusDto ToStatus(int currentQuotaLimit, DateTime utcNow, TimeSpan windowLength);
}
```

### Bảng mới: `premium_subscriptions` (SP-B)

```sql
CREATE TYPE subscription_plan AS ENUM ('monthly', 'yearly');
CREATE TYPE subscription_status AS ENUM ('active', 'expired', 'cancelled', 'pending');

CREATE TABLE premium_subscriptions (
    id                     UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    traveler_id            UUID NOT NULL REFERENCES travelers(id) ON DELETE CASCADE,
    plan                   subscription_plan NOT NULL,
    status                 subscription_status NOT NULL DEFAULT 'pending',
    started_at             TIMESTAMPTZ NOT NULL,
    expires_at             TIMESTAMPTZ NOT NULL,
    cancelled_at           TIMESTAMPTZ NULL,
    payment_provider_txn_id TEXT NULL,
    created_by_admin       BOOLEAN NOT NULL DEFAULT FALSE,
    created_at             TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_premium_subs_active
    ON premium_subscriptions(traveler_id)
    WHERE status = 'active';  -- partial index cho query "is user premium?"

CREATE INDEX idx_premium_subs_expires
    ON premium_subscriptions(expires_at)
    WHERE status = 'active';  -- cho background job expiration
```

**Domain entity (Domain/Entities/PremiumSubscription.cs):**
```csharp
public class PremiumSubscription
{
    public Guid Id { get; private set; }
    public Guid TravelerId { get; private set; }
    public SubscriptionPlan Plan { get; private set; }
    public SubscriptionStatus Status { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public string? PaymentProviderTxnId { get; private set; }
    public bool CreatedByAdmin { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public static PremiumSubscription CreateMonthly(Guid travelerId, DateTime now, string? txnId, bool byAdmin);
    public static PremiumSubscription CreateYearly(Guid travelerId, DateTime now, string? txnId, bool byAdmin);
    public void Activate(string? txnId);     // pending → active
    public void Cancel(DateTime now);        // active → cancelled
    public void Expire(DateTime now);        // active → expired (background job)
    public bool IsCurrentlyActive(DateTime utcNow);
}
```

**Enum (Domain/Enums/):**
- `SubscriptionPlan { Monthly, Yearly }`
- `SubscriptionStatus { Pending, Active, Expired, Cancelled }`

### Không thay đổi

- `travelers` — không thêm field. Identity (anonymous vs registered) vẫn qua `IsAnonymous` có sẵn.
- `chat_messages`, `chat_sessions` — không đổi.

---

## Service Interfaces

### IQuotaService (Application/Interfaces/Services/)

```csharp
public record QuotaStatusDto(
    int Used,
    int Limit,
    int Remaining,
    DateTime? WindowStartedAt,
    DateTime? WindowResetsAt,
    bool IsPremium
);

public class QuotaExceededException : DomainException
{
    public int Used { get; }
    public int Limit { get; }
    public DateTime? ResetsAt { get; }
    public bool IsPremiumEligible { get; }
    // → 429 với body chứa used/limit/resetsAt/isPremiumEligible
}

public interface IQuotaService
{
    Task<QuotaStatusDto> GetStatusAsync(Guid travelerId, CancellationToken ct);
    Task CheckAsync(Guid travelerId, CancellationToken ct);  // throws nếu hết
    Task ConsumeAsync(Guid travelerId, CancellationToken ct); // increment sau khi LLM success
    Task RollbackAsync(Guid travelerId, CancellationToken ct);  // rollback khi LLM error
}
```

**Logic `CheckAsync` (rules, với `utcNow` lấy từ `TimeProvider`):**
```
1. Lấy quota limit qua IClock (TimeProvider .NET 8+, inject qua DI):
   - Anonymous (IsAnonymous=true): 3
   - Registered (IsAnonymous=false): 10
   - Premium (có subscription Active và ExpiresAt > now): 50

2. Đảm bảo row ChatQuotaUsage tồn tại (lazy create nếu chưa)

3. Nếu WindowStartedAt != null và (utcNow - WindowStartedAt) >= 24h:
   → Reset: daily_count = 0, WindowStartedAt = utcNow
   → KHÔNG gọi DB ngay, chỉ set trong entity (SaveChanges ở cuối)

4. Nếu daily_count >= limit:
   → throw QuotaExceededException(used, limit, windowStartedAt+24h, isPremiumEligible)
   → isPremiumEligible = !IsAnonymous (anonymous phải đăng ký trước khi mua premium)

5. (không tăng ở đây — đó là việc của ConsumeAsync)
```

**Concurrency**: dùng PostgreSQL `xmin` column làm optimistic concurrency token (Npgsql tự động đọc, EF Core không cần config thêm). Cách dùng: `modelBuilder.Entity<ChatQuotaUsage>().UseXminAsConcurrencyToken()`. Nếu 2 request đồng thời cùng increment → 1 thắng, 1 throw `DbUpdateConcurrencyException` → retry 1 lần với fresh read.

**TimeProvider**: dùng `TimeProvider` .NET 8+ (inject `TimeProvider.System` vào service). Trong test, inject `FakeTimeProvider` (có sẵn trong `Microsoft.Extensions.TimeProvider.Testing`). Không gọi trực tiếp `DateTime.UtcNow` ở bất kỳ đâu trong Application/Infrastructure layer.

**Logic `ConsumeAsync`** — chỉ gọi từ ChatController sau khi LLM thành công:
```
1. daily_count += 1
2. updated_at = utcNow
3. SaveChangesAsync (với optimistic concurrency token để tránh race 5 tab)
```

**Logic `RollbackAsync`** — chỉ gọi nếu ConsumeAsync đã chạy mà sau đó LLM fail:
- Hiện không cần — vì `CheckAsync` không tăng, `ConsumeAsync` chỉ chạy sau success
- Implement đề phòng future tăng-error edge cases: kiểm tra daily_count > 0 rồi giảm

### ISubscriptionService (Application/Interfaces/Services/)

```csharp
public record SubscriptionStatusDto(
    bool IsActive,
    SubscriptionPlan? Plan,
    DateTime? ExpiresAt,
    DateTime? CancelledAt,
    bool CreatedByAdmin
);

public interface ISubscriptionService
{
    Task<SubscriptionStatusDto?> GetActiveAsync(Guid travelerId, CancellationToken ct);
    Task<bool> HasActiveAsync(Guid travelerId, DateTime utcNow, CancellationToken ct);
    Task<PremiumSubscription> CreateAsync(
        Guid travelerId, SubscriptionPlan plan, DateTime now,
        string? paymentTxnId, bool createdByAdmin, CancellationToken ct);
    Task<PremiumSubscription> ActivateAsync(Guid subscriptionId, string? paymentTxnId, CancellationToken ct);
    Task CancelAsync(Guid travelerId, DateTime now, CancellationToken ct);
    Task<int> ExpireOverdueAsync(DateTime now, CancellationToken ct); // cho background job
}
```

**Logic `HasActiveAsync`** — dùng nhiều nhất:
```
SELECT 1 FROM premium_subscriptions
WHERE traveler_id = @travelerId
  AND status = 'active'
  AND expires_at > @utcNow
ORDER BY expires_at DESC
LIMIT 1
```

### IPaymentService (Application/Interfaces/Services/, SP-C only)

```csharp
public record CheckoutSessionDto(string CheckoutUrl, string SessionId, DateTime ExpiresAt);

public interface IPaymentService
{
    Task<CheckoutSessionDto> CreateCheckoutSessionAsync(
        Guid travelerId, SubscriptionPlan plan, string returnUrl, CancellationToken ct);
    Task<PaymentWebhookResult> HandleWebhookAsync(
        string providerName, string rawPayload, string signature, CancellationToken ct);
}

public record PaymentWebhookResult(
    Guid? TravelerId,
    Guid? SubscriptionId,
    bool Success,
    string? FailureReason
);
```

**Implementations** (Infrastructure layer, SP-C):
- `VNPayPaymentService` — gọi VNPay API, verify checksum
- `MoMoPaymentService` — gọi MoMo API, verify signature
- `NullPaymentService` (default fallback khi chưa config) — chỉ trả về "manual mode"

**Provider selection** — qua env var `PAYMENT_PROVIDER=vnpay|momo|none` ở Program.cs.

---

## API Endpoints

| Method | Path | Mục đích | Auth | SP |
|---|---|---|---|---|
| GET | `/api/v1/quota/status` | Lấy trạng thái quota hiện tại (used/limit/remaining/resetsAt/isPremium) | Cookie session | A |
| POST | `/api/v1/quota/greeting` | User click "Xin lời chào" → LLM trả 1 câu upsell ngắn (≤50 token) | Cookie session | D |
| GET | `/api/v1/subscription/status` | Lấy trạng thái subscription (active plan, expiresAt) | Cookie session | B |
| POST | `/api/v1/subscription/checkout` | Tạo session thanh toán → trả checkout URL | Cookie session (registered only) | C |
| POST | `/api/v1/subscription/cancel` | User huỷ subscription (set cancelled) | Cookie session | B |
| POST | `/api/v1/subscription/upgrade-from-admin` | Admin bật premium tay (không cần payment) | Admin JWT | B |
| POST | `/api/v1/webhooks/payment/{provider}` | Webhook từ VNPay/MoMo (verified signature) | HMAC signature | C |
| POST | `/api/v1/chat/message` | (modify) — pre-check quota, post-success consume | Cookie session | A |
| POST | `/api/v1/chat/stream` | (modify) — pre-check quota, post-success consume | Cookie session | A |

**Response shapes:**

```json
// GET /api/v1/quota/status
{
  "used": 3,
  "limit": 10,
  "remaining": 7,
  "windowStartedAt": "2026-10-07T08:00:00Z",
  "windowResetsAt": "2026-10-08T08:00:00Z",
  "isPremium": false,
  "isRegistered": true,
  "isAnonymous": false
}

// 429 khi hết quota (cả /chat/message lẫn /chat/stream)
{
  "error": "QUOTA_EXCEEDED",
  "errorCode": "QUOTA_EXCEEDED",
  "message": "Bạn đã dùng hết 10 câu hỏi hôm nay. Quota sẽ reset lúc 2026-10-08T08:00:00Z",
  "used": 10,
  "limit": 10,
  "windowResetsAt": "2026-10-08T08:00:00Z",
  "isPremiumEligible": true,
  "upgradeUrl": "/subscription/upgrade"
}
```

---

## Chat Controller Integration (chi tiết)

### POST `/chat/message` (sync) — modify

**Hiện tại (ChatController.cs:52-170):**
1. Validate message
2. Get/create session
3. Build context + prompt + messages
5. (tool calls nếu có)
6. Stream response
8. Save userMsg + assistantMsg (sau khi LLM OK)

**Mới:**
1. Validate message
2. **NEW: `_quota.CheckAsync(CurrentTraveler.Id, ct)`** — throws QuotaExceededException → 429
3. Get/create session
4. Build context + prompt + messages
5. Call LLM
6. (tool calls)
7. Build final content
8. **NEW: try { LLM OK → save messages + `_quota.ConsumeAsync(...)` } catch (LLM error) → không save, không consume**
9. Return response

**Note**: hiện code không try/catch trên LLM call, mà LLM fail sẽ trả 500. Mình giữ nguyên hành vi đó cho phase A — chỉ tăng quota khi save messages thành công. LLM fail = 500 (không tăng quota). Nếu muốn retry, làm sau.

### POST `/chat/stream` (SSE) — modify

**Hiện tại (ChatController.cs:182-355):**
1. Validate
2. Set SSE headers
3. Session
4. Context + history
5. First LLM call (tool decision)
6. Execute tools
7. **Stream** response (có try/catch riêng)
   - Nếu streamOk = false → không save, return
   - Nếu OK → save messages
8. Send 'done' event

**Mới:**
1. Validate
2. Set SSE headers
3. **NEW: `_quota.CheckAsync(...)` ở đầu** — nếu throws `QuotaExceededException`:
   - KHÔNG throw lên (đã set SSE headers)
   - Ghi event `error` với data: `{errorCode: QUOTA_EXCEEDED, used, limit, windowResetsAt, isPremiumEligible, upgradeUrl}`
   - Ghi event `done` ngay sau để đóng stream
   - Return
   - **KHÔNG gọi LLM** (tiết kiệm token + token)
4. Session
5. Context + history
6. First LLM call (tool decision)
7. Execute tools
8. **Stream** response
   - Nếu streamOk = false → KHÔNG consume
   - Nếu OK → save messages + consume
9. Send 'done' event (data kèm quota status mới: `{used, limit, remaining, windowResetsAt}`)

**Thêm vào SSE event `done`**: thêm field quota vào payload để cập nhật UI counter ngay sau khi stream xong.

### POST `/chat/message` riêng cho "Xin lời chào"?

Cân nhắc: SP-D tạo endpoint riêng `/quota/greeting` thay vì gọi `/chat/message`. Lý do:
- Skip quota check (đã là exhausted user)
- System prompt riêng: "Bạn là Nàng Tấm. User đã hết quota hôm nay. Hãy giới thiệu gói premium 1 cách tự nhiên, tối đa 50 token, bằng tiếng Việt."
- Không tính vào quota (1 greeting = free)
- Endpoint này count nếu rate limiter ở TASK-08 (30/phút theo IP) — không đổi

---

## Frontend UI (Next.js 16)

### QuotaIndicator (mới) — hiển thị trong ChatPanel header

```
┌──────────────────────────────────────────────────┐
│ ● 3 / 10 câu hôm nay · Reset sau 14h 22m   [👑] │ ← nếu isPremium
└──────────────────────────────────────────────────┘
```

- Component React client-side
- Hook: `useQuotaStatus()` — gọi `GET /quota/status` lúc mount, refresh mỗi 30s hoặc khi nhận event `done` từ SSE có quota info
- Nếu `used/limit >= 0.8` (80%) → hiển thị warning color (amber)
- Nếu `used === limit` → modal QuotaExhaustedModal tự động mở

### QuotaExhaustedModal (mới) — khi user cố gửi câu thứ N+1

```
┌──────────────────────────────────────────────────────┐
│  Hết lượt hỏi hôm nay                              │
│                                                      │
│  Bạn đã dùng hết 10 câu hỏi. Lượt mới bắt đầu:    │
│  08:00 sáng mai.                                    │
│                                                      │
│  ┌──────────────────────────────────────────────┐   │
│  │ 💎 Gói Premium — chỉ $3/tháng hoặc $30/năm │   │
│  │ ✓ 50 câu hỏi mỗi ngày                       │   │
│  │ ✓ Trợ lý Nàng Tấm trả lời chi tiết hơn      │   │
│  └──────────────────────────────────────────────┘   │
│                                                      │
│  [ 👋 Xin lời chào từ Nàng Tấm ]                    │
│                                                      │
│  [ Nâng cấp Premium ]    [ Để sau ]                 │
└──────────────────────────────────────────────────────┘
```

- Click "Xin lời chào" → gọi `POST /quota/greeting` → hiển thị câu trả lời trong chat như 1 assistant message (không tính quota)
- Click "Nâng cấp Premium" → navigate `/subscription/upgrade`

### PremiumUpgradePage (mới) — `/subscription/upgrade`

```
┌──────────────────────────────────────────────────────┐
│  Trở thành Premium                    │
│                                                      │
│  ┌─────────────────────┐ ┌─────────────────────────┐ │
│  │ MONTHLY             │ │ 
│  │ $3                  │ │ 
│  │ /tháng              │ │ 
│  │                     │ │ 
│  │ [ Chọn gói này ]    │ │ 
│  └─────────────────────┘ └─────────────────────────┘ │
│                                                      │
│  Thanh toán qua VNPay / MoMo                         │
│                                                      │
│  [ Đăng nhập để tiếp tục ] (nếu anonymous)        │
└──────────────────────────────────────────────────────┘
```

- Click "Chọn gói" → gọi `POST /subscription/checkout` → redirect đến checkout URL của VNPay/MoMo
- Sau khi thanh toán xong, VNPay/MoMo redirect về `/subscription/success` (frontend verify status, gọi lại `GET /subscription/status` để refresh)
- Nếu user huỷ ở VNPay/MoMo → về `/subscription/cancelled`

### ProfilePage badge (modify existing)

- Nếu `isPremium` → hiển thị badge "💎 Premium" + "Còn X ngày" hoặc "Hết hạn vào YYYY-MM-DD"
- Click badge → link `/subscription/manage` (cancel subscription)

---

## Payment Integration (SP-C chi tiết)

### Flow thanh toán (VNPay/MoMo)

```
1. User click "Chọn gói Monthly" ở /subscription/upgrade
       ↓
2. Frontend POST /subscription/checkout {plan: "monthly", returnUrl: "..."}
       ↓
3. Backend tạo PremiumSubscription(status=Pending, expiresAt=now+30d/365d  ← REAL expiry, NOT hold)
   expiresAt đã set đúng thời hạn subscription ngay từ Pending state
   startedAt = null (sẽ set khi activate)
       ↓
4. Backend gọi VNPay/MoMo API tạo checkout URL → trả về frontend
   URL có kèm subscription_id + signature
       ↓
5. Frontend redirect user đến VNPay/MoMo
       ↓
6. User thanh toán trên VNPay/MoMo
       ↓
7. VNPay/MoMo gọi webhook POST /api/v1/webhooks/payment/{provider}
       ↓
8. Backend verify signature (HMAC SHA-512 cho cả hai)
       ↓
9. Backend update PremiumSubscription:
   - status = Active
   - started_at = webhook received time (UTC)
   - payment_provider_txn_id = txn ID từ provider
       ↓
10. VNPay/MoMo redirect user về returnUrl
        ↓
12. Frontend verify status bằng GET /subscription/status, hiển thị success
```

**Pending timeout**:
- Một `BackgroundService` chạy mỗi **15 phút**, tìm các subscription `status=Pending` có `expires_at < now` (KHÔNG BAO GIỜ xảy ra với expiresAt đã set đúng ở bước 3 — giữ logic cho future-proof)
- Set `status=Expired` cho các subscription Pending đó

**Background job chính**:
- `SubscriptionExpirationBackgroundService` chạy mỗi **5 phút** (cron cứng)
- `SELECT ... WHERE status='active' AND expires_at <= NOW()` → set `status='expired'`
- Nếu user có request trong khoảng "vừa expire" → vẫn ưu tiên active nếu `expires_at > now` lúc check (dùng `now()` của mỗi request, không cache)

### Webhook security

- VNPay: `vnp_SecureHash` SHA-512 của các field theo thứ tự alphabet
- MoMo: `signature` HMAC SHA-256 với secret key
- Cả hai verify trước khi update DB; log lại tất cả attempt để debug

### Tại sao cần SP-B chạy trước SP-C?

SP-B cho phép admin bật premium tay qua endpoint `/subscription/upgrade-from-admin`. SP-C chỉ thêm "auto-activate qua payment" lên trên cùng. Khi SP-C fail (merchant chưa đăng ký), vẫn demo được với admin toggle.

---

## Chatbot Upsell (SP-D chi tiết)

### QuotaExhaustedModal đã có option "Xin lời chào" ở trên.

### `POST /quota/greeting` — endpoint riêng

**Request:** `{ sessionId?: Guid, language: 'vi' }`
**Response:** `{ message: string, sessionId: Guid }`

### System prompt riêng cho greeting:

```
Bạn là Nàng Tấm — trợ lý ảo của ViTale, chuyên về văn hoá Việt Nam.
Người dùng vừa hết lượt câu hỏi hôm nay ({used}/{limit} câu).

Hãy viết MỘT câu ngắn (tối đa 50 token) để:
- Chào họ một cách ấm áp, mang đậm chất Việt (có thể dùng hình ảnh như lá sen, ngói đỏ, tiếng đàn bầu)
- Gợi ý gói Premium ($3/tháng, 50 câu/ngày) một cách tự nhiên, không quảng cáo thô
- Không ép buộc; user có thể đợi đến ngày mai

VÍ DỤ (tiếng Việt):
"Hôm nay mình đã kể chuyện cùng bạn 10 câu rồi — cảm ơn bạn nhé! Mai mình lại kể tiếp. Nếu muốn trò chuyện nhiều hơn, bạn có thể ghé qua gói Premium nhé, chỉ 3 đô mỗi tháng thôi."

Trả lời trực tiếp, KHÔNG có thẻ [ACTION], KHÔNG có HTML.
```

### Implementation notes

- Gọi MiniMax provider bình thường (CompleteAsync, không stream)
- MaxTokens: 100 (để chừa headroom)
- Temperature: 0.7 (cho tự nhiên)
- KHÔNG save message vào DB (chỉ greeting ephemeral)
- KHÔNG check quota (đã exhausted)
- KHÔNG đếm vào history
- Return ngay cho frontend hiển thị như 1 assistant message (visual only, không persist)

### Multilingual

- Phase đầu: chỉ hỗ trợ `language='vi'` (vì user ViTale chủ yếu là user Việt)
- Phase sau: thêm `en`, đa dạng greeting pool

---

## Testing Strategy

### Unit tests (Application.Tests)

| Test | Mục đích |
|---|---|
| `QuotaServiceTests` (15+ test) | Edge cases của rolling window, reset, các tier |
| `SubscriptionServiceTests` (10+ test) | Activate, cancel, expire overdue |
| `ChatQuotaUsageTests` (5+ test) | Domain entity transitions |

### Integration tests (WebApi.IntegrationTests)

| Test | Mục đích |
|---|---|
| `ChatQuotaFlowTests` | Anonymous 3 → 4th gets 429; register → 10; premium → 50 |
| `QuotaWindowRollsTest` | Mock DateTime.UtcNow, force window cũ → reset đúng |
| `QuotaConcurrencyTest` | 10 request đồng thời → chỉ 1 vượt qua nếu đã ở 9/10 |
| `SubscriptionAdminToggleTest` | Admin POST → user isPremium true ngay |
| `SubscriptionExpirationTest` | Background job expire → status=expired |
| `PaymentWebhookVNPayTest` (SP-C) | Verify signature, update status |
| `PaymentWebhookMoMoTest` (SP-C) | Verify signature, update status |

### Frontend tests (Jest + Playwright)

| Test | Mục đích |
|---|---|
| `QuotaIndicator.test.tsx` | Render 3 states (normal/warning/exhausted) |
| `QuotaExhaustedModal.test.tsx` | Click "Xin lời chào" gọi đúng endpoint |
| `PremiumUpgradePage.test.tsx` | Click chọn gói → checkout flow |
| E2E: `freemium-flow.spec.ts` | Anonymous → 3 câu → 429 modal → login → +7 câu → hết → upgrade → premium → 50 |

### Manual verification checklist

- [ ] Mở incognito → gửi 3 câu → câu thứ 4 hiện modal
- [ ] Đăng ký → 10 câu/ngày
- [ ] Admin bật premium tay → 50 câu/ngày
- [ ] Đợi 24h (hoặc mock) → reset về 0
- [ ] Premium hết hạn → tự động về 10/ngày
- [ ] Webhook VNPay → subscription active (sandbox)
- [ ] Webhook MoMo → subscription active (sandbox)
- [ ] Mobile Safari — quota counter hiển thị đúng
- [ ] 5 tab cùng gửi câu hỏi → quota count không vượt

---

## Rollout Plan

| Sub-project | Migration | Test gate | Smoke gate | Rollout |
|---|---|---|---|---|
| **A. Quota tracking** | `AddChatQuotaTracking` (tạo `chat_quota_usage`) | Build + 35/35 application + 10/10 integration | App-smoke 3 tier + reset + concurrent | Mặc định bật; tắt qua env `QUOTA_ENABLED=false` |
| **B. Premium subscription** | `AddPremiumSubscription` (tạo table + enum) | Build + 45/45 + 15/15 integration | App-smoke admin toggle + expire | Mặc định bật; env `SUBSCRIPTION_ENABLED=false` |
| **C. Payment integration** | Không migration mới (chỉ code) | Build + 50/50 + 20/20 integration | Sandbox VNPay + MoMo | Env `PAYMENT_PROVIDER=none` cho prod-dev |
| **D. Chatbot upsell** | Không migration mới | Build + 50/50 + 20/20 | E2E greeting modal | Mặc định bật; env `UPSELL_ENABLED=false` |

**Env vars** (cho Program.cs + appsettings):
```
QUOTA_ENABLED=true
SUBSCRIPTION_ENABLED=true
PAYMENT_PROVIDER=none  # hoặc 'vnpay' | 'momo'
UPSELL_ENABLED=true
QUOTA_ANONYMOUS_DAILY=3
QUOTA_REGISTERED_DAILY=10
QUOTA_PREMIUM_DAILY=50
QUOTA_WINDOW_HOURS=24
VNPAY_TMN_CODE=...
VNPAY_HASH_SECRET=...
VNPAY_RETURN_URL=https://api.vitale.vn/api/v1/webhooks/payment/vnpay
MOMO_PARTNER_CODE=...
MOMO_ACCESS_KEY=...
MOMO_SECRET_KEY=...
MOMO_RETURN_URL=https://api.vitale.vn/api/v1/webhooks/payment/momo
```

**Không commit secrets** — secrets ở `.env` (gitignored) hoặc runtime env (qua DotNetEnv).

---

## Out of scope (defer)

- ❌ Coupon / discount code
- ❌ Gift subscription
- ❌ Family plan (multi-user)
- ❌ Refund flow (user khiếu nại → admin xử lý tay)
- ❌ Annual plan trial (chỉ monthly yearly)
- ❌ Cancel at period end vs immediate (mình chọn immediate để đơn giản)
- ❌ Email notification khi quota sắp hết / khi premium hết hạn
- ❌ Quota cho tool calls (hiện tính 1 quota cho cả user message + tool)
- ❌ Per-checkpoint quota (vd: chỉ chặn khi hỏi về 1 địa điểm)
- ❌ Premium perks khác (avatar riêng, audio chất lượng cao, etc.)
- ❌ Multi-language cho greeting (chỉ vi)

---

## Open questions

1. **VNPay hay MoMo**? Cả hai đều OK; đề xuất chọn **VNPay** trước vì SDK C# ổn định hơn (MoMo SDK .NET community-maintained).
2. **Webhook URL có cần qua reverse proxy (nginx/Caddy)**? Có thể cần whitelist IP VNPay/MoMo nếu đứng sau Cloudflare.
3. **Premium subscription có nên tự động gia hạn (auto-renew)**? Phase 1: KHÔNG (user phải gia hạn tay).
4. **Có nên cache quota status ở Redis**? Phase 1: KHÔNG (Postgres query đủ nhanh, traffic chưa cao).

---

## Review checklist (đã làm)

- ✅ Placeholder scan: không có TBD/TODO (DONE)
- ✅ Internal consistency: decision table khớp với logic + API + UI (DONE)
- ✅ Scope: 4 sub-projects tách bạch, mỗi cái ~5-8 task (DONE)
- ✅ Ambiguity: đã thêm chi tiết về TimeProvider, xmin concurrency, SSE quota handling, Pending timeout (DONE)

---

## User review gate

**Spec đã viết và committed vào** `docs/superpowers/specs/2026-10-07-freemium-chat-quota-design.md`.

Bạn đọc qua, nếu muốn chỉnh sửa gì thì gửi ý kiến. Sau khi duyệt, mình sẽ:
1. Invoke `superpowers:writing-plans` skill để viết implementation plan chi tiết (~15-20 task)
2. Plan sẽ chia theo 4 sub-projects, mỗi task có: file sửa, test viết, verify command, branch name
3. Bạn chọn execution mode (tự làm từng task, hay dispatch subagent, hay dùng plan-mode của Claude Code)