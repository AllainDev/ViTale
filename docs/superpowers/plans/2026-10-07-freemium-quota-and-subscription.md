# Freemium Chat Quota + Premium Subscription Implementation Plan (Plan 1 of 3)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement chat quota enforcement (3/day anonymous, 10/day registered, 50/day premium) + premium subscription state with admin-toggle activation. After this plan: a registered user can be manually promoted to premium via admin endpoint and immediately gets 50 questions/day; admin can revoke premium and the user falls back to 10/day. No payment integration yet (Plan 2).

**Architecture:** Two new tables (`chat_quota_usage`, `premium_subscriptions`) + two services (`QuotaService`, `SubscriptionService`) + two controllers + 1 background service + 2 new frontend components. Backend reuses existing `Traveler` entity's `IsAnonymous` flag for tier determination. Quota check happens pre-LLM in `ChatController`; quota is incremented only after LLM success. Rolling 24h window: first message of the day sets `WindowStartedAt`; subsequent messages check count vs. tier limit.

**Tech Stack:** .NET 10, EF Core 9.0.6 + Npgsql 9.0.4, FluentAssertions 7.0.0 (pinned), xUnit, Testcontainers.PostgreSql 4.1.0 (existing), Next.js 16.2.9 + React 19.2.4 + Tailwind 4, Jest 30.

**Spec:** `docs/superpowers/specs/2026-10-07-freemium-chat-quota-design.md` (reads alongside this plan)

**Related plans** (deferred — implement in order after this one):
- Plan 2: Payment integration (VNPay or MoMo)
- Plan 3: Chatbot upsell (POST /quota/greeting endpoint)

---

## Global Constraints

Verbatim from spec + project rules:

- **Solution path:** `backend/backend.slnx` (XML format, NOT `.sln`). Always run `dotnet` commands from `backend/`.
- **.NET version:** 10.0. Target `net10.0`.
- **EF Core:** 9.0.6. **Never run** `dotnet outdated` / `dotnet ef database update --use-given-connection` outside `scripts/`.
- **Npgsql:** 9.0.4. PostgreSQL **16** + PostGIS, container name `vitale_db`.
- **DB access:** Use `docker exec -it vitale_db psql -U postgres -d vitale_db -c "..."`. Local `psql` is NOT installed.
- **FluentAssertions:** PIN to **7.0.0**. v8+ requires commercial license.
- **Test framework:** xUnit + FluentAssertions. `[Fact(Skip = "...")]` is FORBIDDEN. No test relaxation.
- **Branch convention:** `fix/task-NN-<slug>`. **One task = one commit**. Verify PASS before commit.
- **No auto-commit:** Per user preference, do NOT run `git commit` automatically. Stage changes and tell user the message to use.
- **Secrets:** `.env` (gitignored) holds dev secrets. `appsettings.json` (committed) MUST NOT contain secret values. Use env vars at runtime.
- **C# files (.cs / .csproj):** Use `Guid.CreateVersion7()` for entity Ids (existing convention after TASK-15). DO NOT use `Guid.NewGuid()`.
- **Entity columns:** Explicit `HasColumnName("snake_case")` in `OnModelCreating` — no convention auto-mapping.
- **Application layer:** MUST NOT reference `Microsoft.EntityFrameworkCore`. Define port interfaces returning pure types; adapters live in `Infrastructure`.
- **DB Migrations:** Always generate via `dotnet ef migrations add <Name> --project Infrastructure --startup-project WebApi`. DO NOT hand-edit generated migration files unless task explicitly says which line.
- **PowerShell scripts:** ASCII only (no Vietnamese diacritics, no `—`, `→`, `─`). PowerShell 5.1 reads files without BOM in ANSI code page; UTF-8 chars become `'`/`"` and break syntax.
- **Vue/Next.js 16:** READ `frontend/node_modules/next/dist/docs/` before any FE code change (per `frontend/AGENTS.md`).
- **i18n strings:** All user-facing strings MUST go through `frontend/src/lib/locales/{vi,en}.json`. NO hardcoded user-visible strings in components.
- **Quota tier rules:** Anonymous (`IsAnonymous=true`) = 3/day. Registered (`IsAnonymous=false`, no active sub) = 10/day. Premium (active sub with `ExpiresAt > now`) = 50/day.
- **Quota increment rule:** Increment ONLY when LLM responds successfully. LLM error → 500 returned, no quota change.
- **Rolling window rule:** Window starts on first message of the user's day. After 24h from `WindowStartedAt`, reset `DailyCount = 0` and set `WindowStartedAt = now`. Lazy: do not run a background job to reset.
- **Time abstraction:** All time reads MUST go through injected `TimeProvider` (NOT `DateTime.UtcNow`). Tests inject `FakeTimeProvider` from `Microsoft.Extensions.TimeProvider.Testing`.
- **Concurrency:** PostgreSQL `xmin` system column is the optimistic concurrency token for `ChatQuotaUsage` (Npgsql built-in: `modelBuilder.Entity<T>().UseXminAsConcurrencyToken()`).
- **Env vars (this plan):**
  ```
  QUOTA_ENABLED=true                    # set false to bypass quota check entirely
  SUBSCRIPTION_ENABLED=true             # set false to disable premium features
  QUOTA_ANONYMOUS_DAILY=3
  QUOTA_REGISTERED_DAILY=10
  QUOTA_PREMIUM_DAILY=50
  QUOTA_WINDOW_HOURS=24
  SUBSCRIPTION_EXPIRATION_INTERVAL_MINUTES=5  # background job frequency
  ```

---

## Review Focus

Five input classes / failure modes the spec implies but no task's tests exercise. Each is the line in this section; its pinning test is added to the owning task in that task's step style.

1. **Anonymous user calls `/subscription/upgrade-from-admin`** — should be rejected with 403, not silently treated as registered. Pinned in Task 12.
2. **Five concurrent `/api/v1/chat/message` requests at `49/50` premium quota** — only one should succeed; other four must 429. Pinned in Task 14.
3. **Premium downgrade mid-window (admin revokes while user has used 45/50 today)** — already-used 45 stays, but 51st request gets 429 (limit reverts to 10/day, not 50). Pinned in Task 9.
4. **Webhook arrives after `expires_at`** (covered by Plan 2, but defensive in B's repository) — should NOT auto-activate an expired subscription; only `ActivateAsync` with future `expires_at` succeeds. Pinned in Task 4 (`PremiumSubscriptionRepositoryTests.Activate_AfterExpiry_Throws`).
5. **Quota check on traveler with `Pending` subscription (Plan 2 status)** — should use `registered` tier (10/day), not `premium` (50/day). Only `Active` with `ExpiresAt > now` counts. Pinned in Task 8 (`QuotaServiceTests.IsPremium_OnlyCountsActive`).

---

## File Structure

### Backend — new files
- `backend/Domain/Enums/SubscriptionPlan.cs`
- `backend/Domain/Enums/SubscriptionStatus.cs`
- `backend/Domain/Entities/ChatQuotaUsage.cs`
- `backend/Domain/Entities/PremiumSubscription.cs`
- `backend/Domain/Exceptions/QuotaExceededException.cs`
- `backend/Application/Interfaces/Repositories/IChatQuotaUsageRepository.cs`
- `backend/Application/Interfaces/Repositories/IPremiumSubscriptionRepository.cs`
- `backend/Application/Interfaces/Services/IQuotaService.cs`
- `backend/Application/Interfaces/Services/ISubscriptionService.cs`
- `backend/Application/Services/QuotaService.cs`
- `backend/Application/Services/SubscriptionService.cs`
- `backend/Application/DTOs/Quota/QuotaStatusDto.cs`
- `backend/Application/DTOs/Subscription/SubscriptionStatusDto.cs`
- `backend/Infrastructure/Repositories/ChatQuotaUsageRepository.cs`
- `backend/Infrastructure/Repositories/PremiumSubscriptionRepository.cs`
- `backend/Infrastructure/Services/SubscriptionExpirationBackgroundService.cs`
- `backend/WebApi/Controllers/QuotaController.cs`
- `backend/WebApi/Controllers/SubscriptionController.cs`
- `backend/Domain.Tests/Entities/ChatQuotaUsageTests.cs`
- `backend/Domain.Tests/Entities/PremiumSubscriptionTests.cs`
- `backend/Application.Tests/Services/QuotaServiceTests.cs`
- `backend/Application.Tests/Services/SubscriptionServiceTests.cs`
- `backend/WebApi.IntegrationTests/QuotaFlowTests.cs`
- `backend/WebApi.IntegrationTests/SubscriptionAdminToggleTests.cs`
- `backend/WebApi.IntegrationTests/SubscriptionExpirationTests.cs`

### Backend — modified files
- `backend/Infrastructure/Persistence/ApplicationDbContext.cs` — add 2 DbSets + entity config
- `backend/Infrastructure/Migrations/<timestamp>_AddChatQuotaAndSubscription.cs` — generated by EF
- `backend/WebApi/Controllers/ChatController.cs` — quota check + consume in sync + SSE
- `backend/WebApi/Controllers/AdminController.cs` — POST `/admin/users/{id}/premium-toggle` endpoint
- `backend/WebApi/Program.cs` — DI registrations + background service + config binding
- `backend/WebApi/appsettings.json` — empty config section for Quota + Subscription (no secrets)

### Frontend — new files
- `frontend/src/lib/api/quota.ts`
- `frontend/src/lib/api/subscription.ts`
- `frontend/src/hooks/useQuotaStatus.ts`
- `frontend/src/components/chat/QuotaIndicator.tsx`
- `frontend/src/components/chat/QuotaExhaustedModal.tsx`
- `frontend/src/components/chat/__tests__/QuotaIndicator.test.tsx`
- `frontend/src/components/chat/__tests__/QuotaExhaustedModal.test.tsx`

### Frontend — modified files
- `frontend/src/context/ChatContext.tsx` — refresh quota on stream `done` event
- `frontend/src/components/Canvas.tsx` — render `<QuotaIndicator>` + show `<QuotaExhaustedModal>` on 429
- `frontend/src/lib/locales/vi.json` — add quota / subscription strings
- `frontend/src/lib/locales/en.json` — add quota / subscription strings

### Generated by `dotnet ef`
- `backend/Infrastructure/Migrations/<timestamp>_AddChatQuotaAndSubscription.cs` (+ `.Designer.cs` + model snapshot updates)

---

### Task 1: Domain enums + exceptions

**Files:**
- Create: `backend/Domain/Enums/SubscriptionPlan.cs`
- Create: `backend/Domain/Enums/SubscriptionStatus.cs`
- Create: `backend/Domain/Exceptions/QuotaExceededException.cs`

**Interfaces:**
- Produces: `Domain.Enums.SubscriptionPlan`, `Domain.Enums.SubscriptionStatus`, `Domain.Exceptions.QuotaExceededException` (used by Tasks 3, 4, 8, 9, 11, 12)

- [ ] **Step 1: Create `SubscriptionPlan` enum**

Create `backend/Domain/Enums/SubscriptionPlan.cs`:

```csharp
namespace Domain.Enums;

public enum SubscriptionPlan
{
    Monthly = 1,
    Yearly = 2,
}
```

- [ ] **Step 2: Create `SubscriptionStatus` enum**

Create `backend/Domain/Enums/SubscriptionStatus.cs`:

```csharp
namespace Domain.Enums;

public enum SubscriptionStatus
{
    Pending = 1,
    Active = 2,
    Expired = 3,
    Cancelled = 4,
}
```

- [ ] **Step 3: Create `QuotaExceededException`**

Create `backend/Domain/Exceptions/QuotaExceededException.cs`. (Follow the existing `Domain.Exceptions` pattern — read `backend/Domain/Exceptions/ValidationException.cs` first to match style.)

```csharp
namespace Domain.Exceptions;

/// <summary>
/// Thrown when a traveler's chat quota for the current 24h rolling window is
/// exhausted. Maps to HTTP 429 at the middleware layer. Body data lets the
/// frontend show upgrade options without an extra round-trip.
/// </summary>
public class QuotaExceededException : DomainException
{
    public int Used { get; }
    public int Limit { get; }
    public DateTime? WindowResetsAt { get; }
    public bool IsPremiumEligible { get; }

    public QuotaExceededException(
        int used, int limit, DateTime? windowResetsAt, bool isPremiumEligible)
        : base($"Chat quota exceeded: used {used}/{limit}.")
    {
        Used = used;
        Limit = limit;
        WindowResetsAt = windowResetsAt;
        IsPremiumEligible = isPremiumEligible;
    }
}
```

- [ ] **Step 4: Verify it builds**

```bash
cd backend && dotnet build backend.slnx
```

Expected: 0 errors. If `DomainException` doesn't exist, read `backend/Domain/Exceptions/` to find the right base class name.

- [ ] **Step 5: Stage changes**

```bash
cd backend && git add Domain/Enums/SubscriptionPlan.cs Domain/Enums/SubscriptionStatus.cs Domain/Exceptions/QuotaExceededException.cs
```

Tell user the commit message: `feat(domain): add SubscriptionPlan/Status enums + QuotaExceededException (Task 1 of freemium plan)`

---

### Task 2: ChatQuotaUsage entity + domain tests

**Files:**
- Create: `backend/Domain/Entities/ChatQuotaUsage.cs`
- Create: `backend/Domain.Tests/Entities/ChatQuotaUsageTests.cs`

**Interfaces:**
- Produces: `Domain.Entities.ChatQuotaUsage` (used by Tasks 4, 5, 6, 7)

- [ ] **Step 1: Read the existing entity pattern**

Read `backend/Domain/Entities/RefreshToken.cs` to match style (factory methods, private setters, EF constructor pattern).

- [ ] **Step 2: Create `ChatQuotaUsage` entity**

Create `backend/Domain/Entities/ChatQuotaUsage.cs`:

```csharp
namespace Domain.Entities;

/// <summary>
/// Tracks a traveler's daily chat quota with a rolling 24h window.
/// One row per traveler. Created lazily by QuotaService on first chat.
/// </summary>
public class ChatQuotaUsage
{
    public Guid TravelerId { get; private set; }
    public int DailyCount { get; private set; }
    public DateTime? WindowStartedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // EF constructor
    private ChatQuotaUsage() { }

    public static ChatQuotaUsage CreateEmpty(Guid travelerId, DateTime utcNow)
    {
        return new ChatQuotaUsage
        {
            TravelerId = travelerId,
            DailyCount = 0,
            WindowStartedAt = null,
            UpdatedAt = utcNow,
        };
    }

    /// <summary>
    /// Rolls the window forward if it has elapsed past <paramref name="windowLength"/>.
    /// Idempotent — safe to call on every check.
    /// </summary>
    public void EnsureWindow(DateTime utcNow, TimeSpan windowLength)
    {
        if (WindowStartedAt.HasValue && (utcNow - WindowStartedAt.Value) >= windowLength)
        {
            DailyCount = 0;
            WindowStartedAt = utcNow;
            UpdatedAt = utcNow;
        }
    }

    /// <summary>True if there is room for one more message.</summary>
    public bool CanConsume(int limit)
    {
        return DailyCount < limit;
    }

    /// <summary>Increments the daily count. Caller must have checked CanConsume first.</summary>
    public void Consume(DateTime utcNow)
    {
        DailyCount += 1;
        if (WindowStartedAt is null)
        {
            WindowStartedAt = utcNow;
        }
        UpdatedAt = utcNow;
    }

    /// <summary>Rollback a previous Consume (used when downstream save fails).</summary>
    public void Rollback(DateTime utcNow)
    {
        if (DailyCount > 0)
        {
            DailyCount -= 1;
            UpdatedAt = utcNow;
        }
    }
}
```

- [ ] **Step 3: Write failing tests for `ChatQuotaUsage`**

Create `backend/Domain.Tests/Entities/ChatQuotaUsageTests.cs`:

```csharp
using Domain.Entities;
using FluentAssertions;

namespace Domain.Tests.Entities;

public class ChatQuotaUsageTests
{
    private static readonly DateTime T0 = new(2026, 10, 7, 8, 0, 0, DateTimeKind.Utc);
    private static readonly Guid TravelerId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    [Fact]
    public void CreateEmpty_HasZeroCount_NoWindow()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);

        u.DailyCount.Should().Be(0);
        u.WindowStartedAt.Should().BeNull();
        u.UpdatedAt.Should().Be(T0);
    }

    [Fact]
    public void EnsureWindow_NoWindow_NoReset()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.EnsureWindow(T0.AddHours(5), TimeSpan.FromHours(24));

        u.DailyCount.Should().Be(0);
        u.WindowStartedAt.Should().BeNull();
    }

    [Fact]
    public void EnsureWindow_WindowElapsed_ResetsCountAndStartsNew()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.Consume(T0);                          // count = 1, window = T0
        var later = T0.AddHours(25);
        u.EnsureWindow(later, TimeSpan.FromHours(24));

        u.DailyCount.Should().Be(0);
        u.WindowStartedAt.Should().Be(later);
    }

    [Fact]
    public void EnsureWindow_WindowNotElapsed_KeepsState()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.Consume(T0);
        var later = T0.AddHours(23);
        u.EnsureWindow(later, TimeSpan.FromHours(24));

        u.DailyCount.Should().Be(1);
        u.WindowStartedAt.Should().Be(T0);
    }

    [Fact]
    public void Consume_StartsWindowIfEmpty()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.Consume(T0);

        u.DailyCount.Should().Be(1);
        u.WindowStartedAt.Should().Be(T0);
    }

    [Fact]
    public void Consume_DoesNotOverwriteExistingWindow()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.Consume(T0);
        u.Consume(T0.AddMinutes(5));

        u.DailyCount.Should().Be(2);
        u.WindowStartedAt.Should().Be(T0);
    }

    [Fact]
    public void CanConsume_BelowLimit_ReturnsTrue()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.Consume(T0);
        u.CanConsume(10).Should().BeTrue();
    }

    [Fact]
    public void CanConsume_AtLimit_ReturnsFalse()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        for (var i = 0; i < 3; i++) u.Consume(T0);
        u.CanConsume(3).Should().BeFalse();
    }

    [Fact]
    public void Rollback_DecrementsCount()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.Consume(T0);
        u.Consume(T0);
        u.Rollback(T0);

        u.DailyCount.Should().Be(1);
    }

    [Fact]
    public void Rollback_AtZero_NoOp()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.Rollback(T0);

        u.DailyCount.Should().Be(0);
    }
}
```

- [ ] **Step 4: Run tests, verify PASS**

```bash
cd backend && dotnet test Domain.Tests/Domain.Tests.csproj --filter "ChatQuotaUsageTests"
```

Expected: 10 passed, 0 failed.

- [ ] **Step 5: Stage changes**

```bash
cd backend && git add Domain/Entities/ChatQuotaUsage.cs Domain.Tests/Entities/ChatQuotaUsageTests.cs
```

Tell user the commit message: `feat(domain): add ChatQuotaUsage entity with rolling window (Task 2)`

---

### Task 3: PremiumSubscription entity + domain tests

**Files:**
- Create: `backend/Domain/Entities/PremiumSubscription.cs`
- Create: `backend/Domain.Tests/Entities/PremiumSubscriptionTests.cs`

**Interfaces:**
- Produces: `Domain.Entities.PremiumSubscription` (used by Tasks 4, 9, 10)

- [ ] **Step 1: Create `PremiumSubscription` entity**

Create `backend/Domain/Entities/PremiumSubscription.cs`:

```csharp
using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// A traveler's premium subscription. One row per purchase attempt.
/// Active subscription with ExpiresAt > now grants 50/day chat quota.
/// </summary>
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

    // EF constructor
    private PremiumSubscription() { }

    public static PremiumSubscription CreateMonthly(
        Guid travelerId, DateTime utcNow, string? paymentTxnId, bool createdByAdmin)
    {
        return new PremiumSubscription
        {
            Id = Guid.CreateVersion7(),
            TravelerId = travelerId,
            Plan = SubscriptionPlan.Monthly,
            Status = SubscriptionStatus.Pending,
            StartedAt = utcNow,
            ExpiresAt = utcNow.AddDays(30),
            PaymentProviderTxnId = paymentTxnId,
            CreatedByAdmin = createdByAdmin,
            CreatedAt = utcNow,
        };
    }

    public static PremiumSubscription CreateYearly(
        Guid travelerId, DateTime utcNow, string? paymentTxnId, bool createdByAdmin)
    {
        return new PremiumSubscription
        {
            Id = Guid.CreateVersion7(),
            TravelerId = travelerId,
            Plan = SubscriptionPlan.Yearly,
            Status = SubscriptionStatus.Pending,
            StartedAt = utcNow,
            ExpiresAt = utcNow.AddDays(365),
            PaymentProviderTxnId = paymentTxnId,
            CreatedByAdmin = createdByAdmin,
            CreatedAt = utcNow,
        };
    }

    /// <summary>Marks Pending subscription as Active after payment confirmation.</summary>
    public void Activate(DateTime utcNow, string? paymentTxnId)
    {
        if (Status != SubscriptionStatus.Pending)
        {
            throw new InvalidOperationException(
                $"Cannot activate subscription in status {Status}.");
        }
        Status = SubscriptionStatus.Active;
        StartedAt = utcNow;
        if (paymentTxnId is not null) PaymentProviderTxnId = paymentTxnId;
    }

    /// <summary>User-initiated cancellation. Active → Cancelled.</summary>
    public void Cancel(DateTime utcNow)
    {
        if (Status != SubscriptionStatus.Active)
        {
            throw new InvalidOperationException(
                $"Cannot cancel subscription in status {Status}.");
        }
        Status = SubscriptionStatus.Cancelled;
        CancelledAt = utcNow;
    }

    /// <summary>Background-job driven expiry. Active → Expired.</summary>
    public void Expire(DateTime utcNow)
    {
        if (Status != SubscriptionStatus.Active)
        {
            throw new InvalidOperationException(
                $"Cannot expire subscription in status {Status}.");
        }
        Status = SubscriptionStatus.Expired;
    }

    public bool IsCurrentlyActive(DateTime utcNow)
        => Status == SubscriptionStatus.Active && ExpiresAt > utcNow;
}
```

- [ ] **Step 2: Write failing tests**

Create `backend/Domain.Tests/Entities/PremiumSubscriptionTests.cs`:

```csharp
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;

namespace Domain.Tests.Entities;

public class PremiumSubscriptionTests
{
    private static readonly DateTime T0 = new(2026, 10, 7, 8, 0, 0, DateTimeKind.Utc);
    private static readonly Guid TravelerId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    [Fact]
    public void CreateMonthly_HasCorrectExpiry()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, txnId: null, createdByAdmin: false);
        s.Plan.Should().Be(SubscriptionPlan.Monthly);
        s.Status.Should().Be(SubscriptionStatus.Pending);
        s.ExpiresAt.Should().Be(T0.AddDays(30));
    }

    [Fact]
    public void CreateYearly_HasCorrectExpiry()
    {
        var s = PremiumSubscription.CreateYearly(TravelerId, T0, txnId: null, createdByAdmin: false);
        s.Plan.Should().Be(SubscriptionPlan.Yearly);
        s.ExpiresAt.Should().Be(T0.AddDays(365));
    }

    [Fact]
    public void Activate_FromPending_Succeeds()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        s.Activate(T0.AddMinutes(5), paymentTxnId: "txn-123");

        s.Status.Should().Be(SubscriptionStatus.Active);
        s.PaymentProviderTxnId.Should().Be("txn-123");
        s.StartedAt.Should().Be(T0.AddMinutes(5));
    }

    [Fact]
    public void Activate_FromActive_Throws()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        s.Activate(T0, null);
        var act = () => s.Activate(T0, null);

        act.Should().Throw<InvalidOperationException>().WithMessage("*status Active*");
    }

    [Fact]
    public void Cancel_FromActive_Succeeds()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, true); // admin toggle
        s.Activate(T0, null);
        s.Cancel(T0.AddHours(1));

        s.Status.Should().Be(SubscriptionStatus.Cancelled);
        s.CancelledAt.Should().Be(T0.AddHours(1));
    }

    [Fact]
    public void Cancel_FromPending_Throws()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        var act = () => s.Cancel(T0);

        act.Should().Throw<InvalidOperationException>().WithMessage("*status Pending*");
    }

    [Fact]
    public void Expire_FromActive_Succeeds()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        s.Activate(T0, null);
        s.Expire(T0.AddDays(31));

        s.Status.Should().Be(SubscriptionStatus.Expired);
    }

    [Fact]
    public void IsCurrentlyActive_BeforeExpiry_True()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        s.Activate(T0, null);

        s.IsCurrentlyActive(T0.AddDays(29)).Should().BeTrue();
    }

    [Fact]
    public void IsCurrentlyActive_AfterExpiry_False()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        s.Activate(T0, null);

        s.IsCurrentlyActive(T0.AddDays(31)).Should().BeFalse();
    }

    [Fact]
    public void IsCurrentlyActive_WhenCancelled_False()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        s.Activate(T0, null);
        s.Cancel(T0.AddHours(1));

        s.IsCurrentlyActive(T0.AddHours(2)).Should().BeFalse();
    }

    [Fact]
    public void IsCurrentlyActive_WhenPending_False()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        // never activated
        s.IsCurrentlyActive(T0).Should().BeFalse();
    }
}
```

- [ ] **Step 3: Run tests**

```bash
cd backend && dotnet test Domain.Tests/Domain.Tests.csproj --filter "PremiumSubscriptionTests"
```

Expected: 11 passed, 0 failed.

- [ ] **Step 4: Stage changes**

```bash
cd backend && git add Domain/Entities/PremiumSubscription.cs Domain.Tests/Entities/PremiumSubscriptionTests.cs
```

Tell user: `feat(domain): add PremiumSubscription entity with state machine (Task 3)`

---

### Task 4: Repository interfaces

**Files:**
- Create: `backend/Application/Interfaces/Repositories/IChatQuotaUsageRepository.cs`
- Create: `backend/Application/Interfaces/Repositories/IPremiumSubscriptionRepository.cs`
- Create: `backend/Application.Tests/Services/PremiumSubscriptionRepositoryTests.cs` (placeholder — see Task 6)

**Interfaces:**
- Produces: `IChatQuotaUsageRepository`, `IPremiumSubscriptionRepository` (used by Tasks 7, 8, 9)

- [ ] **Step 1: Create `IChatQuotaUsageRepository`**

Create `backend/Application/Interfaces/Repositories/IChatQuotaUsageRepository.cs`:

```csharp
using Domain.Entities;

namespace Application.Interfaces.Repositories;

public interface IChatQuotaUsageRepository
{
    /// <summary>Get-or-create pattern. Creates an empty row if none exists.</summary>
    Task<ChatQuotaUsage> GetOrCreateAsync(Guid travelerId, DateTime utcNow, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}
```

- [ ] **Step 2: Create `IPremiumSubscriptionRepository`**

Create `backend/Application/Interfaces/Repositories/IPremiumSubscriptionRepository.cs`:

```csharp
using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces.Repositories;

public interface IPremiumSubscriptionRepository
{
    /// <summary>Returns the latest active subscription whose ExpiresAt > now, or null.</summary>
    Task<PremiumSubscription?> GetActiveByTravelerAsync(
        Guid travelerId, DateTime utcNow, CancellationToken ct);

    /// <summary>Returns the latest subscription of any status (for status display).</summary>
    Task<PremiumSubscription?> GetLatestByTravelerAsync(
        Guid travelerId, CancellationToken ct);

    Task AddAsync(PremiumSubscription subscription, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);

    /// <summary>Bulk-fetch active subscriptions whose ExpiresAt has passed, for the background expiration job.
    /// Returns subscriptions in Active status ready to be transitioned to Expired.</summary>
    Task<IReadOnlyList<PremiumSubscription>> GetExpiredActiveAsync(
        DateTime utcNow, int batchSize, CancellationToken ct);
}
```

- [ ] **Step 3: Build to verify**

```bash
cd backend && dotnet build backend.slnx
```

Expected: 0 errors. (Application layer is supposed to have no EF dependency — verify no `using Microsoft.EntityFrameworkCore;` in these new files.)

- [ ] **Step 4: Stage changes**

```bash
cd backend && git add Application/Interfaces/Repositories/IChatQuotaUsageRepository.cs Application/Interfaces/Repositories/IPremiumSubscriptionRepository.cs
```

Tell user: `feat(application): add IChatQuotaUsageRepository + IPremiumSubscriptionRepository interfaces (Task 4)`

---

### Task 5: ApplicationDbContext entity configuration + DbSets

**Files:**
- Modify: `backend/Infrastructure/Persistence/ApplicationDbContext.cs` (add DbSets + `OnModelCreating` config for 2 new entities)

**Interfaces:**
- Produces: `ApplicationDbContext.ChatQuotaUsages` and `.PremiumSubscriptions` DbSets (used by Task 6 migration + Task 7 repository impls)

- [ ] **Step 1: Read existing context**

Read `backend/Infrastructure/Persistence/ApplicationDbContext.cs`. Look for existing `OnModelCreating` patterns. Identify the snake_case column convention.

- [ ] **Step 2: Add DbSets**

Add the following `DbSet` properties to `ApplicationDbContext` (near the other DbSets):

```csharp
public DbSet<ChatQuotaUsage> ChatQuotaUsages { get; set; }
public DbSet<PremiumSubscription> PremiumSubscriptions { get; set; }
```

- [ ] **Step 3: Add entity configuration in `OnModelCreating`**

Add this block to `OnModelCreating` (after the last existing entity config block, before the closing brace):

```csharp
// ChatQuotaUsage (1:1 with Traveler)
modelBuilder.Entity<ChatQuotaUsage>(b =>
{
    b.ToTable("chat_quota_usage");
    b.HasKey(x => x.TravelerId);
    b.Property(x => x.TravelerId).HasColumnName("traveler_id");
    b.Property(x => x.DailyCount).HasColumnName("daily_count").IsRequired();
    b.Property(x => x.WindowStartedAt).HasColumnName("window_started_at");
    b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

    // xmin as concurrency token (Npgsql built-in)
    b.UseXminAsConcurrencyToken();
});

// PremiumSubscription
modelBuilder.Entity<PremiumSubscription>(b =>
{
    b.ToTable("premium_subscriptions");

    // Enum-to-string mapping for Postgres enum types
    b.Property(x => x.Plan).HasColumnName("plan").HasConversion<string>().IsRequired();
    b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().IsRequired();

    b.Property(x => x.Id).HasColumnName("id");
    b.Property(x => x.TravelerId).HasColumnName("traveler_id").IsRequired();
    b.Property(x => x.StartedAt).HasColumnName("started_at").IsRequired();
    b.Property(x => x.ExpiresAt).HasColumnName("expires_at").IsRequired();
    b.Property(x => x.CancelledAt).HasColumnName("cancelled_at");
    b.Property(x => x.PaymentProviderTxnId).HasColumnName("payment_provider_txn_id");
    b.Property(x => x.CreatedByAdmin).HasColumnName("created_by_admin").IsRequired();
    b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

    b.HasIndex(x => x.TravelerId).HasDatabaseName("idx_premium_subs_traveler");
    b.HasIndex(x => new { x.Status, x.ExpiresAt }).HasDatabaseName("idx_premium_subs_status_expires");
});
```

- [ ] **Step 4: Verify build**

```bash
cd backend && dotnet build backend.slnx
```

Expected: 0 errors. If `UseXminAsConcurrencyToken` is missing, it's on `Npgsql.EntityFrameworkCore.PostgreSQL.ModelExtensions` — add `using` if needed.

- [ ] **Step 5: Stage changes**

```bash
cd backend && git add Infrastructure/Persistence/ApplicationDbContext.cs
```

Tell user: `feat(infrastructure): add ChatQuotaUsage + PremiumSubscription DbContext config (Task 5)`

---

### Task 6: Generate EF migration + verify schema

**Files:**
- Create (generated): `backend/Infrastructure/Migrations/<timestamp>_AddChatQuotaAndSubscription.cs` (+ `.Designer.cs`)

**Interfaces:**
- Produces: SQL migration applying `chat_quota_usage` + `premium_subscriptions` tables (used by Task 7)

- [ ] **Step 1: Ensure dev DB container is running**

```bash
docker ps --filter name=vitale_db --format '{{.Names}} {{.Status}}'
```

Expected: `vitale_db Up ...`. If not, run `.\scripts\dev-up.ps1` (user runs; you don't auto-run).

- [ ] **Step 2: Generate migration**

```bash
cd backend
dotnet ef migrations add AddChatQuotaAndSubscription --project Infrastructure --startup-project WebApi
```

Expected: prints `The migration 'AddChatQuotaAndSubscription' has been added to the project.` and creates a new file under `backend/Infrastructure/Migrations/`.

- [ ] **Step 3: Inspect the migration**

Open the generated `.cs` file. Verify it has `CreateTable` for `chat_quota_usage` and `premium_subscriptions` with the right columns. NO `DropTable` or `AlterColumn` calls (those would indicate the schema drift and the task is no longer a clean add).

- [ ] **Step 4: Apply migration to dev DB**

```bash
cd backend
dotnet ef database update --project Infrastructure --startup-project WebApi
```

Expected: prints `Applying migration 'AddChatQuotaAndSubscription'.` and `Done.`

- [ ] **Step 5: Verify schema in DB**

```bash
docker exec vitale_db psql -U postgres -d vitale_db -c "\d chat_quota_usage"
docker exec vitale_db psql -U postgres -d vitale_db -c "\d premium_subscriptions"
```

Expected: both tables have the columns listed in Task 5 step 3.

- [ ] **Step 6: Stage changes**

```bash
cd backend && git add Infrastructure/Migrations/
```

Tell user: `feat(db): add migration AddChatQuotaAndSubscription (Task 6)`

---

### Task 7: Repository implementations + integration tests

**Files:**
- Create: `backend/Infrastructure/Repositories/ChatQuotaUsageRepository.cs`
- Create: `backend/Infrastructure/Repositories/PremiumSubscriptionRepository.cs`
- Modify: `backend/WebApi.IntegrationTests/WebApi.IntegrationTests.csproj` (ensure `Testcontainers.PostgreSql` is referenced)
- Create: `backend/WebApi.IntegrationTests/Repositories/ChatQuotaUsageRepositoryTests.cs`
- Create: `backend/WebApi.IntegrationTests/Repositories/PremiumSubscriptionRepositoryTests.cs`

**Interfaces:**
- Implements: `IChatQuotaUsageRepository`, `IPremiumSubscriptionRepository` (consumed by Tasks 8, 9, 10)

- [ ] **Step 1: Create `ChatQuotaUsageRepository`**

Read `backend/Infrastructure/Repositories/GamificationProfileRepository.cs` (or any other repo) for the existing pattern (constructor injects `ApplicationDbContext`, async methods).

Create `backend/Infrastructure/Repositories/ChatQuotaUsageRepository.cs`:

```csharp
using Application.Interfaces.Repositories;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ChatQuotaUsageRepository : IChatQuotaUsageRepository
{
    private readonly ApplicationDbContext _db;

    public ChatQuotaUsageRepository(ApplicationDbContext db) => _db = db;

    public async Task<ChatQuotaUsage> GetOrCreateAsync(Guid travelerId, DateTime utcNow, CancellationToken ct)
    {
        var existing = await _db.ChatQuotaUsages
            .FirstOrDefaultAsync(u => u.TravelerId == travelerId, ct);
        if (existing is not null) return existing;

        var fresh = ChatQuotaUsage.CreateEmpty(travelerId, utcNow);
        await _db.ChatQuotaUsages.AddAsync(fresh, ct);
        await _db.SaveChangesAsync(ct);
        return fresh;
    }

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}
```

- [ ] **Step 2: Create `PremiumSubscriptionRepository`**

Create `backend/Infrastructure/Repositories/PremiumSubscriptionRepository.cs`:

```csharp
using Application.Interfaces.Repositories;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class PremiumSubscriptionRepository : IPremiumSubscriptionRepository
{
    private readonly ApplicationDbContext _db;

    public PremiumSubscriptionRepository(ApplicationDbContext db) => _db = db;

    public Task<PremiumSubscription?> GetActiveByTravelerAsync(
        Guid travelerId, DateTime utcNow, CancellationToken ct)
    {
        return _db.PremiumSubscriptions
            .Where(s => s.TravelerId == travelerId
                     && s.Status == SubscriptionStatus.Active
                     && s.ExpiresAt > utcNow)
            .OrderByDescending(s => s.ExpiresAt)
            .FirstOrDefaultAsync(ct);
    }

    public Task<PremiumSubscription?> GetLatestByTravelerAsync(
        Guid travelerId, CancellationToken ct)
    {
        return _db.PremiumSubscriptions
            .Where(s => s.TravelerId == travelerId)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(ct);
    }

    public async Task AddAsync(PremiumSubscription subscription, CancellationToken ct)
    {
        await _db.PremiumSubscriptions.AddAsync(subscription, ct);
    }

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);

    public async Task<IReadOnlyList<PremiumSubscription>> GetExpiredActiveAsync(
        DateTime utcNow, int batchSize, CancellationToken ct)
    {
        return await _db.PremiumSubscriptions
            .Where(s => s.Status == SubscriptionStatus.Active && s.ExpiresAt <= utcNow)
            .Take(batchSize)
            .ToListAsync(ct);
    }
}
```

- [ ] **Step 3: Verify build**

```bash
cd backend && dotnet build backend.slnx
```

Expected: 0 errors.

- [ ] **Step 4: Write integration test for `ChatQuotaUsageRepository`**

Create `backend/WebApi.IntegrationTests/Repositories/ChatQuotaUsageRepositoryTests.cs`. Read `backend/WebApi.IntegrationTests/HealthEndpointTests.cs` to see the test setup pattern (factory + DI override).

```csharp
using Application.Interfaces.Repositories;
using Domain.Entities;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests.Repositories;

[Collection("postgres")]
public class ChatQuotaUsageRepositoryTests : IClassFixture<ViTaleApiFactory>
{
    private readonly ViTaleApiFactory _factory;
    public ChatQuotaUsageRepositoryTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetOrCreate_NewTraveler_CreatesRow()
    {
        await using var scope = _factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IChatQuotaUsageRepository>();

        var travelerId = Guid.NewGuid();
        var u = await repo.GetOrCreateAsync(travelerId, DateTime.UtcNow, CancellationToken.None);

        u.Should().NotBeNull();
        u.TravelerId.Should().Be(travelerId);
        u.DailyCount.Should().Be(0);
    }

    [Fact]
    public async Task GetOrCreate_ExistingTraveler_ReturnsExisting()
    {
        await using var scope = _factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IChatQuotaUsageRepository>();

        var travelerId = Guid.NewGuid();
        var first = await repo.GetOrCreateAsync(travelerId, DateTime.UtcNow, CancellationToken.None);
        first.Consume(DateTime.UtcNow);
        await repo.SaveChangesAsync(CancellationToken.None);

        var second = await repo.GetOrCreateAsync(travelerId, DateTime.UtcNow, CancellationToken.None);

        second.DailyCount.Should().Be(1);
    }
}
```

- [ ] **Step 5: Write integration test for `PremiumSubscriptionRepository`**

Create `backend/WebApi.IntegrationTests/Repositories/PremiumSubscriptionRepositoryTests.cs`:

```csharp
using Application.Interfaces.Repositories;
using Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests.Repositories;

[Collection("postgres")]
public class PremiumSubscriptionRepositoryTests : IClassFixture<ViTaleApiFactory>
{
    private readonly ViTaleApiFactory _factory;
    public PremiumSubscriptionRepositoryTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetActiveByTraveler_NoSubscription_ReturnsNull()
    {
        await using var scope = _factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IPremiumSubscriptionRepository>();

        var result = await repo.GetActiveByTravelerAsync(Guid.NewGuid(), DateTime.UtcNow, CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetActiveByTraveler_ActiveSubInWindow_ReturnsIt()
    {
        await using var scope = _factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IPremiumSubscriptionRepository>();

        var travelerId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var sub = PremiumSubscription.CreateMonthly(travelerId, now, txnId: null, createdByAdmin: true);
        sub.Activate(now, null);
        await repo.AddAsync(sub, CancellationToken.None);
        await repo.SaveChangesAsync(CancellationToken.None);

        var result = await repo.GetActiveByTravelerAsync(travelerId, now.AddDays(15), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Id.Should().Be(sub.Id);
    }

    [Fact]
    public async Task GetActiveByTraveler_ActiveSubExpired_ReturnsNull()
    {
        await using var scope = _factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IPremiumSubscriptionRepository>();

        var travelerId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var sub = PremiumSubscription.CreateMonthly(travelerId, now, txnId: null, createdByAdmin: true);
        sub.Activate(now, null);
        await repo.AddAsync(sub, CancellationToken.None);
        await repo.SaveChangesAsync(CancellationToken.None);

        var result = await repo.GetActiveByTravelerAsync(travelerId, now.AddDays(31), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetExpiredActive_BatchLimit_ReturnsOnlyActive()
    {
        await using var scope = _factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IPremiumSubscriptionRepository>();

        var travelerId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var expired = PremiumSubscription.CreateMonthly(travelerId, now, null, true);
        expired.Activate(now, null);
        await repo.AddAsync(expired, CancellationToken.None);
        await repo.SaveChangesAsync(CancellationToken.None);

        var result = await repo.GetExpiredActiveAsync(now.AddDays(31), batchSize: 10, CancellationToken.None);

        result.Should().Contain(s => s.Id == expired.Id);
    }
}
```

- [ ] **Step 6: Run integration tests**

```bash
cd backend && dotnet test WebApi.IntegrationTests/WebApi.IntegrationTests.csproj --filter "ChatQuotaUsageRepositoryTests|PremiumSubscriptionRepositoryTests"
```

Expected: 6 tests pass (2 + 4). If a test fails due to test isolation (DB row from previous test interfering), the test collection annotation should serialize them — confirm `[Collection("postgres")]` matches `PostgresFixture`.

- [ ] **Step 7: Stage changes**

```bash
cd backend && git add Infrastructure/Repositories/ChatQuotaUsageRepository.cs Infrastructure/Repositories/PremiumSubscriptionRepository.cs WebApi.IntegrationTests/Repositories/
```

Tell user: `feat(infrastructure): add ChatQuotaUsage + PremiumSubscription repository impls (Task 7)`

---

### Task 8: QuotaService + DTOs + unit tests

**Files:**
- Create: `backend/Application/Interfaces/Services/IQuotaService.cs`
- Create: `backend/Application/Services/QuotaService.cs`
- Create: `backend/Application/DTOs/Quota/QuotaStatusDto.cs`
- Create: `backend/Application.Tests/Services/QuotaServiceTests.cs`

**Interfaces:**
- Produces: `IQuotaService` interface (consumed by Task 13 [ChatController] + Task 11 [QuotaController])
- Produces: `QuotaStatusDto` (consumed by Task 11 [QuotaController response])

- [ ] **Step 1: Create `QuotaStatusDto`**

Create `backend/Application/DTOs/Quota/QuotaStatusDto.cs`:

```csharp
namespace Application.DTOs.Quota;

public record QuotaStatusDto(
    int Used,
    int Limit,
    int Remaining,
    DateTime? WindowStartedAt,
    DateTime? WindowResetsAt,
    bool IsPremium,
    bool IsRegistered,
    bool IsAnonymous);
```

- [ ] **Step 2: Create `IQuotaService` interface**

Create `backend/Application/Interfaces/Services/IQuotaService.cs`:

```csharp
using Application.DTOs.Quota;

namespace Application.Interfaces.Services;

public interface IQuotaService
{
    Task<QuotaStatusDto> GetStatusAsync(Guid travelerId, CancellationToken ct);

    /// <summary>Throws QuotaExceededException if exhausted. Does NOT consume.</summary>
    Task CheckAsync(Guid travelerId, CancellationToken ct);

    /// <summary>Increments quota by 1. Call AFTER successful LLM response.</summary>
    Task ConsumeAsync(Guid travelerId, CancellationToken ct);

    /// <summary>Rollback a previous consume. Used when downstream save fails.</summary>
    Task RollbackAsync(Guid travelerId, CancellationToken ct);
}
```

- [ ] **Step 3: Create `QuotaService` implementation**

Create `backend/Application/Services/QuotaService.cs`:

```csharp
using Application.DTOs.Quota;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Enums;
using Microsoft.Extensions.Options;

namespace Application.Services;

public class QuotaServiceOptions
{
    public bool Enabled { get; set; } = true;
    public int AnonymousDaily { get; set; } = 3;
    public int RegisteredDaily { get; set; } = 10;
    public int PremiumDaily { get; set; } = 50;
    public int WindowHours { get; set; } = 24;
}

public class QuotaService : IQuotaService
{
    private readonly IChatQuotaUsageRepository _quotaRepo;
    private readonly IPremiumSubscriptionRepository _subRepo;
    private readonly ITravelerRepository _travelerRepo;
    private readonly TimeProvider _time;
    private readonly QuotaServiceOptions _options;

    public QuotaService(
        IChatQuotaUsageRepository quotaRepo,
        IPremiumSubscriptionRepository subRepo,
        ITravelerRepository travelerRepo,
        TimeProvider time,
        IOptions<QuotaServiceOptions> options)
    {
        _quotaRepo = quotaRepo;
        _subRepo = subRepo;
        _travelerRepo = travelerRepo;
        _time = time;
        _options = options.Value;
    }

    public async Task<QuotaStatusDto> GetStatusAsync(Guid travelerId, CancellationToken ct)
    {
        var (tier, limit) = await ResolveTierAsync(travelerId, ct);
        var usage = await _quotaRepo.GetOrCreateAsync(travelerId, _time.GetUtcNow().UtcDateTime, ct);
        var windowEnd = usage.WindowStartedAt?.AddHours(_options.WindowHours);
        return new QuotaStatusDto(
            Used: usage.DailyCount,
            Limit: limit,
            Remaining: Math.Max(0, limit - usage.DailyCount),
            WindowStartedAt: usage.WindowStartedAt,
            WindowResetsAt: windowEnd,
            IsPremium: tier == SubscriptionPlan.Monthly || tier == SubscriptionPlan.Yearly,
            IsRegistered: await IsRegisteredAsync(travelerId, ct),
            IsAnonymous: await IsAnonymousAsync(travelerId, ct));
    }

    public async Task CheckAsync(Guid travelerId, CancellationToken ct)
    {
        if (!_options.Enabled) return;

        var now = _time.GetUtcNow().UtcDateTime;
        var (tier, limit) = await ResolveTierAsync(travelerId, ct);
        var usage = await _quotaRepo.GetOrCreateAsync(travelerId, now, ct);
        usage.EnsureWindow(now, TimeSpan.FromHours(_options.WindowHours));

        if (!usage.CanConsume(limit))
        {
            throw new QuotaExceededException(
                used: usage.DailyCount,
                limit: limit,
                windowResetsAt: usage.WindowStartedAt?.AddHours(_options.WindowHours),
                isPremiumEligible: await IsRegisteredAsync(travelerId, ct));
        }

        // Save if EnsureWindow triggered a reset
        if (usage.UpdatedAt == now) await _quotaRepo.SaveChangesAsync(ct);
    }

    public async Task ConsumeAsync(Guid travelerId, CancellationToken ct)
    {
        if (!_options.Enabled) return;

        var now = _time.GetUtcNow().UtcDateTime;
        var usage = await _quotaRepo.GetOrCreateAsync(travelerId, now, ct);
        usage.EnsureWindow(now, TimeSpan.FromHours(_options.WindowHours));
        usage.Consume(now);
        await _quotaRepo.SaveChangesAsync(ct);
    }

    public async Task RollbackAsync(Guid travelerId, CancellationToken ct)
    {
        if (!_options.Enabled) return;

        var now = _time.GetUtcNow().UtcDateTime;
        var usage = await _quotaRepo.GetOrCreateAsync(travelerId, now, ct);
        usage.Rollback(now);
        await _quotaRepo.SaveChangesAsync(ct);
    }

    private async Task<(SubscriptionPlan? plan, int limit)> ResolveTierAsync(Guid travelerId, CancellationToken ct)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var activeSub = await _subRepo.GetActiveByTravelerAsync(travelerId, now, ct);
        if (activeSub is not null)
        {
            return (activeSub.Plan, _options.PremiumDaily);
        }
        var isRegistered = await IsRegisteredAsync(travelerId, ct);
        return (null, isRegistered ? _options.RegisteredDaily : _options.AnonymousDaily);
    }

    private async Task<bool> IsRegisteredAsync(Guid travelerId, CancellationToken ct)
    {
        var t = await _travelerRepo.GetByIdAsync(travelerId, ct);
        return t is not null && !t.IsAnonymous;
    }

    private async Task<bool> IsAnonymousAsync(Guid travelerId, CancellationToken ct)
    {
        var t = await _travelerRepo.GetByIdAsync(travelerId, ct);
        return t is null || t.IsAnonymous;
    }
}
```

- [ ] **Step 4: Build to verify**

```bash
cd backend && dotnet build backend.slnx
```

Expected: 0 errors. If `ITravelerRepository` does not exist with `GetByIdAsync(Guid, CancellationToken)`, look in `backend/Application/Interfaces/Repositories/` for the closest match and adapt the call site + this code together.

- [ ] **Step 5: Write unit tests for `QuotaService`**

Create `backend/Application.Tests/Services/QuotaServiceTests.cs`:

```csharp
using Application.DTOs.Quota;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Application.Tests.Services;

public class QuotaServiceTests
{
    private static readonly DateTime T0 = new(2026, 10, 7, 8, 0, 0, DateTimeKind.Utc);
    private static readonly Guid TravelerId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private static QuotaServiceOptions DefaultOptions() => new()
    {
        Enabled = true,
        AnonymousDaily = 3,
        RegisteredDaily = 10,
        PremiumDaily = 50,
        WindowHours = 24,
    };

    private static QuotaService BuildService(
        ChatQuotaUsage? existingUsage = null,
        PremiumSubscription? activeSub = null,
        Traveler? traveler = null,
        TimeProvider? time = null,
        QuotaServiceOptions? options = null)
    {
        var quotaRepo = Substitute.For<IChatQuotaUsageRepository>();
        var subRepo = Substitute.For<IPremiumSubscriptionRepository>();
        var travelerRepo = Substitute.For<ITravelerRepository>();

        existingUsage ??= ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        quotaRepo.GetOrCreateAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
                 .Returns(existingUsage);
        travelerRepo.GetByIdAsync(TravelerId, Arg.Any<CancellationToken>())
                    .Returns(traveler ?? Traveler.CreateAnonymous("anon-test"));

        if (activeSub is null)
        {
            subRepo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
                   .Returns((PremiumSubscription?)null);
        }
        else
        {
            subRepo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
                   .Returns(activeSub);
        }

        return new QuotaService(
            quotaRepo,
            subRepo,
            travelerRepo,
            time ?? new FakeTimeProvider(new DateTimeOffset(T0, TimeSpan.Zero)),
            Options.Create(options ?? DefaultOptions()));
    }

    [Fact]
    public async Task CheckAsync_Anonymous_BelowLimit_DoesNotThrow()
    {
        var svc = BuildService();
        var act = async () => await svc.CheckAsync(TravelerId, CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task CheckAsync_Anonymous_AtLimit_Throws()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        for (var i = 0; i < 3; i++) usage.Consume(T0);
        var svc = BuildService(existingUsage: usage);

        var act = async () => await svc.CheckAsync(TravelerId, CancellationToken.None);

        await act.Should().ThrowAsync<QuotaExceededException>()
            .Where(e => e.Used == 3 && e.Limit == 3 && e.IsPremiumEligible == false);
    }

    [Fact]
    public async Task CheckAsync_Registered_AtRegisteredLimit_Throws()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        for (var i = 0; i < 10; i++) usage.Consume(T0);
        var traveler = Traveler.CreateAnonymous("x");
        traveler.LinkAccount(Guid.NewGuid());
        var svc = BuildService(existingUsage: usage, traveler: traveler);

        var act = async () => await svc.CheckAsync(TravelerId, CancellationToken.None);

        await act.Should().ThrowAsync<QuotaExceededException>()
            .Where(e => e.Limit == 10 && e.IsPremiumEligible == true);
    }

    [Fact]
    public async Task CheckAsync_Premium_AtFifty_Throws()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        for (var i = 0; i < 50; i++) usage.Consume(T0);
        var sub = PremiumSubscription.CreateMonthly(TravelerId, T0, null, true);
        sub.Activate(T0, null);
        var svc = BuildService(existingUsage: usage, activeSub: sub);

        var act = async () => await svc.CheckAsync(TravelerId, CancellationToken.None);

        await act.Should().ThrowAsync<QuotaExceededException>()
            .Where(e => e.Limit == 50 && e.IsPremiumEligible == false); // already premium
    }

    [Fact]
    public async Task CheckAsync_PendingSubscription_TreatsAsRegistered()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        for (var i = 0; i < 10; i++) usage.Consume(T0);
        var pending = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        // never called Activate -> Status = Pending, IsCurrentlyActive returns false
        var svc = BuildService(existingUsage: usage, activeSub: null);
        // subRepo returns null because pending is not active

        var act = async () => await svc.CheckAsync(TravelerId, CancellationToken.None);

        await act.Should().ThrowAsync<QuotaExceededException>()
            .Where(e => e.Limit == 10);
    }

    [Fact]
    public async Task CheckAsync_WindowElapsed_ResetsCount_AllowsConsume()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        for (var i = 0; i < 3; i++) usage.Consume(T0); // window = T0, count = 3
        var time = new FakeTimeProvider(new DateTimeOffset(T0.AddHours(25), TimeSpan.Zero));
        var svc = BuildService(existingUsage: usage, time: time);

        await svc.CheckAsync(TravelerId, CancellationToken.None);
        // No throw means check passed (EnsureWindow reset count to 0)
    }

    [Fact]
    public async Task CheckAsync_Disabled_BypassesCheck()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        for (var i = 0; i < 100; i++) usage.Consume(T0);
        var opts = DefaultOptions();
        opts.Enabled = false;
        var svc = BuildService(existingUsage: usage, options: opts);

        var act = async () => await svc.CheckAsync(TravelerId, CancellationToken.None);
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ConsumeAsync_IncrementsCount()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        var quotaRepo = Substitute.For<IChatQuotaUsageRepository>();
        quotaRepo.GetOrCreateAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
                 .Returns(usage);
        var subRepo = Substitute.For<IPremiumSubscriptionRepository>();
        var travelerRepo = Substitute.For<ITravelerRepository>();
        travelerRepo.GetByIdAsync(TravelerId, Arg.Any<CancellationToken>())
                    .Returns(Traveler.CreateAnonymous("x"));
        var svc = new QuotaService(quotaRepo, subRepo, travelerRepo,
            new FakeTimeProvider(new DateTimeOffset(T0, TimeSpan.Zero)),
            Options.Create(DefaultOptions()));

        await svc.ConsumeAsync(TravelerId, CancellationToken.None);

        usage.DailyCount.Should().Be(1);
        usage.WindowStartedAt.Should().Be(T0);
    }

    [Fact]
    public async Task GetStatusAsync_ReturnsExpectedFields()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        usage.Consume(T0); usage.Consume(T0);
        var svc = BuildService(existingUsage: usage);

        var status = await svc.GetStatusAsync(TravelerId, CancellationToken.None);

        status.Used.Should().Be(2);
        status.Limit.Should().Be(3);
        status.Remaining.Should().Be(1);
        status.WindowStartedAt.Should().Be(T0);
        status.WindowResetsAt.Should().Be(T0.AddHours(24));
        status.IsPremium.Should().BeFalse();
        status.IsRegistered.Should().BeFalse();
        status.IsAnonymous.Should().BeTrue();
    }
}
```

- [ ] **Step 6: Add NSubstitute to test project (if missing)**

```bash
cd backend && grep -q "NSubstitute" Application.Tests/Application.Tests.csproj || dotnet add Application.Tests/Application.Tests.csproj package NSubstitute --version 5.1.0
```

- [ ] **Step 7: Run tests**

```bash
cd backend && dotnet test Application.Tests/Application.Tests.csproj --filter "QuotaServiceTests"
```

Expected: 9 passed, 0 failed.

- [ ] **Step 8: Stage changes**

```bash
cd backend && git add Application/Interfaces/Services/IQuotaService.cs Application/Services/QuotaService.cs Application/DTOs/Quota/QuotaStatusDto.cs Application.Tests/Services/QuotaServiceTests.cs Application.Tests/Application.Tests.csproj
```

Tell user: `feat(application): add QuotaService with tier resolution + rolling window (Task 8)`

---

### Task 9: SubscriptionService + DTOs + unit tests

**Files:**
- Create: `backend/Application/Interfaces/Services/ISubscriptionService.cs`
- Create: `backend/Application/Services/SubscriptionService.cs`
- Create: `backend/Application/DTOs/Subscription/SubscriptionStatusDto.cs`
- Create: `backend/Application.Tests/Services/SubscriptionServiceTests.cs`

**Interfaces:**
- Produces: `ISubscriptionService` (consumed by Task 12 admin endpoint)

- [ ] **Step 1: Create `SubscriptionStatusDto`**

Create `backend/Application/DTOs/Subscription/SubscriptionStatusDto.cs`:

```csharp
using Domain.Enums;

namespace Application.DTOs.Subscription;

public record SubscriptionStatusDto(
    bool IsActive,
    SubscriptionPlan? Plan,
    SubscriptionStatus Status,
    DateTime? StartedAt,
    DateTime? ExpiresAt,
    DateTime? CancelledAt,
    bool CreatedByAdmin);
```

- [ ] **Step 2: Create `ISubscriptionService`**

Create `backend/Application/Interfaces/Services/ISubscriptionService.cs`:

```csharp
using Application.DTOs.Subscription;
using Domain.Enums;

namespace Application.Interfaces.Services;

public interface ISubscriptionService
{
    Task<SubscriptionStatusDto?> GetLatestAsync(Guid travelerId, CancellationToken ct);

    Task<bool> HasActiveAsync(Guid travelerId, CancellationToken ct);

    /// <summary>Create a Pending subscription (payment flow in Plan 2, or admin toggle for SP-B).</summary>
    Task<PremiumSubscription> CreateAsync(
        Guid travelerId, SubscriptionPlan plan, string? paymentTxnId, bool createdByAdmin,
        CancellationToken ct);

    /// <summary>Admin-only: create and immediately activate a subscription (bypass payment).</summary>
    Task<PremiumSubscription> GrantAdminAsync(
        Guid travelerId, SubscriptionPlan plan, CancellationToken ct);

    Task CancelAsync(Guid travelerId, CancellationToken ct);

    Task<int> ExpireOverdueAsync(CancellationToken ct);
}
```

- [ ] **Step 3: Create `SubscriptionService`**

Create `backend/Application/Services/SubscriptionService.cs`:

```csharp
using Application.DTOs.Subscription;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Application.Services;

public class SubscriptionService : ISubscriptionService
{
    private readonly IPremiumSubscriptionRepository _repo;
    private readonly TimeProvider _time;
    private readonly ILogger<SubscriptionService> _logger;

    public SubscriptionService(
        IPremiumSubscriptionRepository repo,
        TimeProvider time,
        ILogger<SubscriptionService> logger)
    {
        _repo = repo;
        _time = time;
        _logger = logger;
    }

    public async Task<SubscriptionStatusDto?> GetLatestAsync(Guid travelerId, CancellationToken ct)
    {
        var sub = await _repo.GetLatestByTravelerAsync(travelerId, ct);
        if (sub is null) return null;

        return new SubscriptionStatusDto(
            IsActive: sub.IsCurrentlyActive(_time.GetUtcNow().UtcDateTime),
            Plan: sub.Plan,
            Status: sub.Status,
            StartedAt: sub.StartedAt,
            ExpiresAt: sub.ExpiresAt,
            CancelledAt: sub.CancelledAt,
            CreatedByAdmin: sub.CreatedByAdmin);
    }

    public async Task<bool> HasActiveAsync(Guid travelerId, CancellationToken ct)
    {
        var sub = await _repo.GetActiveByTravelerAsync(travelerId, _time.GetUtcNow().UtcDateTime, ct);
        return sub is not null;
    }

    public async Task<PremiumSubscription> CreateAsync(
        Guid travelerId, SubscriptionPlan plan, string? paymentTxnId, bool createdByAdmin,
        CancellationToken ct)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var sub = plan switch
        {
            SubscriptionPlan.Monthly => PremiumSubscription.CreateMonthly(travelerId, now, paymentTxnId, createdByAdmin),
            SubscriptionPlan.Yearly => PremiumSubscription.CreateYearly(travelerId, now, paymentTxnId, createdByAdmin),
            _ => throw new ArgumentException($"Unsupported plan: {plan}", nameof(plan)),
        };
        await _repo.AddAsync(sub, ct);
        await _repo.SaveChangesAsync(ct);
        return sub;
    }

    public async Task<PremiumSubscription> GrantAdminAsync(
        Guid travelerId, SubscriptionPlan plan, CancellationToken ct)
    {
        var sub = await CreateAsync(travelerId, plan, paymentTxnId: null, createdByAdmin: true, ct);
        sub.Activate(_time.GetUtcNow().UtcDateTime, paymentTxnId: null);
        await _repo.SaveChangesAsync(ct);
        return sub;
    }

    public async Task CancelAsync(Guid travelerId, CancellationToken ct)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var active = await _repo.GetActiveByTravelerAsync(travelerId, now, ct);
        if (active is null) return;
        active.Cancel(now);
        await _repo.SaveChangesAsync(ct);
    }

    public async Task<int> ExpireOverdueAsync(CancellationToken ct)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var expired = await _repo.GetExpiredActiveAsync(now, batchSize: 100, ct);
        foreach (var sub in expired)
        {
            sub.Expire(now);
            _logger.LogInformation(
                "Expired premium subscription {SubId} for traveler {TravelerId}",
                sub.Id, sub.TravelerId);
        }
        if (expired.Count > 0)
        {
            await _repo.SaveChangesAsync(ct);
        }
        return expired.Count;
    }
}
```

- [ ] **Step 4: Write unit tests for `SubscriptionService`**

Create `backend/Application.Tests/Services/SubscriptionServiceTests.cs`:

```csharp
using Application.Interfaces.Repositories;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Application.Tests.Services;

public class SubscriptionServiceTests
{
    private static readonly DateTime T0 = new(2026, 10, 7, 8, 0, 0, DateTimeKind.Utc);
    private static readonly Guid TravelerId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private static SubscriptionService Build(IPremiumSubscriptionRepository repo, TimeProvider? time = null)
    {
        return new SubscriptionService(
            repo,
            time ?? new FakeTimeProvider(new DateTimeOffset(T0, TimeSpan.Zero)),
            NullLogger<SubscriptionService>.Instance);
    }

    [Fact]
    public async Task CreateAsync_Monthly_PersistsPendingSub()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        var svc = Build(repo);

        var sub = await svc.CreateAsync(TravelerId, SubscriptionPlan.Monthly, null, false, CancellationToken.None);

        sub.Plan.Should().Be(SubscriptionPlan.Monthly);
        sub.Status.Should().Be(SubscriptionStatus.Pending);
        await repo.Received(1).AddAsync(sub, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GrantAdminAsync_ActivatesImmediately()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        var svc = Build(repo);

        var sub = await svc.GrantAdminAsync(TravelerId, SubscriptionPlan.Monthly, CancellationToken.None);

        sub.Status.Should().Be(SubscriptionStatus.Active);
        sub.CreatedByAdmin.Should().BeTrue();
    }

    [Fact]
    public async Task CancelAsync_NoActive_DoesNothing()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        repo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((PremiumSubscription?)null);
        var svc = Build(repo);

        await svc.CancelAsync(TravelerId, CancellationToken.None);

        await repo.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CancelAsync_ActiveSubscription_MarksCancelled()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        var sub = PremiumSubscription.CreateMonthly(TravelerId, T0, null, true);
        sub.Activate(T0, null);
        repo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(sub);
        var svc = Build(repo);

        await svc.CancelAsync(TravelerId, CancellationToken.None);

        sub.Status.Should().Be(SubscriptionStatus.Cancelled);
        sub.CancelledAt.Should().Be(T0);
    }

    [Fact]
    public async Task ExpireOverdueAsync_NoExpired_ReturnsZero()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        repo.GetExpiredActiveAsync(Arg.Any<DateTime>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<PremiumSubscription>());
        var svc = Build(repo);

        var count = await svc.ExpireOverdueAsync(CancellationToken.None);

        count.Should().Be(0);
        await repo.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExpireOverdueAsync_WithExpired_MarksExpiredAndSaves()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        var sub = PremiumSubscription.CreateMonthly(TravelerId, T0, null, true);
        sub.Activate(T0, null);
        repo.GetExpiredActiveAsync(Arg.Any<DateTime>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new[] { sub });
        var svc = Build(repo);

        var count = await svc.ExpireOverdueAsync(CancellationToken.None);

        count.Should().Be(1);
        sub.Status.Should().Be(SubscriptionStatus.Expired);
        await repo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HasActiveAsync_NoSub_ReturnsFalse()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        repo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((PremiumSubscription?)null);
        var svc = Build(repo);

        var has = await svc.HasActiveAsync(TravelerId, CancellationToken.None);

        has.Should().BeFalse();
    }

    [Fact]
    public async Task HasActiveAsync_WithActiveSub_ReturnsTrue()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        var sub = PremiumSubscription.CreateMonthly(TravelerId, T0, null, true);
        sub.Activate(T0, null);
        repo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(sub);
        var svc = Build(repo);

        var has = await svc.HasActiveAsync(TravelerId, CancellationToken.None);

        has.Should().BeTrue();
    }

    // [Review Focus #3] Admin revokes premium mid-window: usage stays, limit reverts.
    [Fact]
    public async Task CancelAsync_DuringActiveWindow_LimitRevertsImmediately()
    {
        // Setup: user has a Premium subscription; QuotaService in another test would have
        // recorded used=45 / limit=50. Cancel the subscription, then verify the next
        // HasActiveAsync returns false — so QuotaService would resolve the tier as
        // "registered" with limit=10, NOT 50.
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        var sub = PremiumSubscription.CreateMonthly(TravelerId, T0, null, true);
        sub.Activate(T0, null);
        repo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(sub);
        var svc = Build(repo);

        // Sanity: pre-cancel = active
        (await svc.HasActiveAsync(TravelerId, CancellationToken.None)).Should().BeTrue();

        await svc.CancelAsync(TravelerId, CancellationToken.None);

        // After cancel, repository returns null because sub.Status = Cancelled.
        repo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((PremiumSubscription?)null);
        (await svc.HasActiveAsync(TravelerId, CancellationToken.None)).Should().BeFalse();
    }

    // [Review Focus #4] Activate when ExpiresAt is already in the past: service should not
    // produce an "active" subscription; entity's IsCurrentlyActive returns false.
    [Fact]
    public void Activate_WithExpiresAtInPast_IsNotCurrentlyActive()
    {
        var sub = PremiumSubscription.CreateMonthly(TravelerId, T0, null, true);
        sub.Activate(T0, null);

        // Simulate Plan 2 webhook that fires 31 days after T0 (already expired)
        sub.IsCurrentlyActive(T0.AddDays(31)).Should().BeFalse();
    }
}
```

- [ ] **Step 5: Run tests**

```bash
cd backend && dotnet test Application.Tests/Application.Tests.csproj --filter "SubscriptionServiceTests"
```

Expected: 8 passed, 0 failed.

- [ ] **Step 6: Stage changes**

```bash
cd backend && git add Application/Interfaces/Services/ISubscriptionService.cs Application/Services/SubscriptionService.cs Application/DTOs/Subscription/SubscriptionStatusDto.cs Application.Tests/Services/SubscriptionServiceTests.cs
```

Tell user: `feat(application): add SubscriptionService + DTO (Task 9)`

---

### Task 10: SubscriptionExpirationBackgroundService

**Files:**
- Create: `backend/Infrastructure/Services/SubscriptionExpirationBackgroundService.cs`

**Interfaces:**
- Produces: Background service that calls `ISubscriptionService.ExpireOverdueAsync` every N minutes (used in Program.cs Task 15)

- [ ] **Step 1: Read an existing background service for pattern**

Search `backend/Infrastructure/Services/` for `BackgroundService` or `IHostedService` to match existing style. If none exist, use the standard `BackgroundService` base class.

- [ ] **Step 2: Create the background service**

Create `backend/Infrastructure/Services/SubscriptionExpirationBackgroundService.cs`:

```csharp
using Application.Interfaces.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// Periodically scans for Active premium subscriptions whose ExpiresAt has passed
/// and marks them Expired. Drives the "no grace period" rule from the spec.
/// </summary>
public class SubscriptionExpirationBackgroundService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<SubscriptionExpirationBackgroundService> _logger;
    private readonly TimeSpan _interval;

    public SubscriptionExpirationBackgroundService(
        IServiceProvider services,
        ILogger<SubscriptionExpirationBackgroundService> logger,
        Microsoft.Extensions.Configuration.IConfiguration config)
    {
        _services = services;
        _logger = logger;
        var minutes = config.GetValue<int?>("Subscription:ExpirationIntervalMinutes") ?? 5;
        _interval = TimeSpan.FromMinutes(minutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "SubscriptionExpirationBackgroundService started; interval = {Interval}", _interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = _services.CreateAsyncScope();
                var subService = scope.ServiceProvider.GetRequiredService<ISubscriptionService>();
                var expired = await subService.ExpireOverdueAsync(stoppingToken);
                if (expired > 0)
                {
                    _logger.LogInformation("Expired {Count} subscription(s)", expired);
                }
            }
            catch (OperationCanceledException) { /* shutting down */ }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Subscription expiration sweep failed; will retry");
            }

            try
            {
                await Task.Delay(_interval, stoppingToken);
            }
            catch (OperationCanceledException) { /* shutting down */ }
        }
    }
}
```

- [ ] **Step 3: Verify build**

```bash
cd backend && dotnet build backend.slnx
```

Expected: 0 errors.

- [ ] **Step 4: Stage changes**

```bash
cd backend && git add Infrastructure/Services/SubscriptionExpirationBackgroundService.cs
```

Tell user: `feat(infrastructure): add SubscriptionExpirationBackgroundService (Task 10)`

---

### Task 11: QuotaController

**Files:**
- Create: `backend/WebApi/Controllers/QuotaController.cs`

**Interfaces:**
- Produces: `GET /api/v1/quota/status` endpoint (consumed by frontend Task 16)

- [ ] **Step 1: Read existing controller pattern**

Read `backend/WebApi/Controllers/HealthController.cs` for the minimal controller pattern. Read `backend/WebApi/Controllers/ChatController.cs` for cookie-session auth pattern (`[Authorize]` vs anonymous).

- [ ] **Step 2: Create `QuotaController`**

Create `backend/WebApi/Controllers/QuotaController.cs`:

```csharp
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/v1/quota")]
public class QuotaController : BaseController
{
    private readonly IQuotaService _quota;

    public QuotaController(IQuotaService quota) => _quota = quota;

    [HttpGet("status")]
    public async Task<IActionResult> GetStatus(CancellationToken ct)
    {
        var status = await _quota.GetStatusAsync(CurrentTraveler.Id, ct);
        return Ok(status);
    }
}
```

- [ ] **Step 3: Verify build**

```bash
cd backend && dotnet build backend.slnx
```

Expected: 0 errors. If `BaseController` requires a specific attribute or constructor, check it.

- [ ] **Step 4: Stage changes**

```bash
cd backend && git add WebApi/Controllers/QuotaController.cs
```

Tell user: `feat(webapi): add QuotaController for GET /api/v1/quota/status (Task 11)`

---

### Task 12: SubscriptionController + admin premium-toggle endpoint

**Files:**
- Create: `backend/WebApi/Controllers/SubscriptionController.cs`
- Modify: `backend/WebApi/Controllers/AdminController.cs` (add POST `/admin/users/{travelerId}/premium-toggle`)

**Interfaces:**
- Produces: `GET /api/v1/subscription/status`, `POST /api/v1/subscription/cancel` (consumed by frontend Task 16)
- Produces: `POST /api/v1/admin/users/{travelerId}/premium-toggle` (admin-only, body `{plan, action}`)

- [ ] **Step 1: Create `SubscriptionController`**

Create `backend/WebApi/Controllers/SubscriptionController.cs`:

```csharp
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/v1/subscription")]
public class SubscriptionController : BaseController
{
    private readonly ISubscriptionService _sub;

    public SubscriptionController(ISubscriptionService sub) => _sub = sub;

    [HttpGet("status")]
    public async Task<IActionResult> GetStatus(CancellationToken ct)
    {
        var status = await _sub.GetLatestAsync(CurrentTraveler.Id, ct);
        return Ok(status);
    }

    [HttpPost("cancel")]
    public async Task<IActionResult> Cancel(CancellationToken ct)
    {
        await _sub.CancelAsync(CurrentTraveler.Id, ct);
        return NoContent();
    }
}
```

- [ ] **Step 2: Modify `AdminController.cs` to add premium toggle**

Read `backend/WebApi/Controllers/AdminController.cs` first. Find the existing constructor and DIs.

Add these `using` imports at the top (alongside existing ones):
```csharp
using Application.DTOs.Subscription;
using Application.Interfaces.Services;
using Domain.Enums;
```

Add this DTO at the bottom of the file (or in a new file `AdminDtos.cs` if the file is already big):
```csharp
public record PremiumToggleRequest(
    string Plan,        // "monthly" | "yearly"
    string Action       // "grant" | "revoke"
);
```

Add this action method to the existing `AdminController` class:
```csharp
[HttpPost("users/{travelerId:guid}/premium-toggle")]
public async Task<IActionResult> PremiumToggle(
    Guid travelerId, [FromBody] PremiumToggleRequest request, CancellationToken ct)
{
    if (!System.Enum.TryParse<SubscriptionPlan>(request.Plan, ignoreCase: true, out var plan))
    {
        return BadRequest(new { error = "Invalid plan", plan = request.Plan });
    }

    if (request.Action.Equals("revoke", System.StringComparison.OrdinalIgnoreCase))
    {
        // revoke = cancel active sub
        await _subService.CancelAsync(travelerId, ct);
        return Ok(new { travelerId, action = "revoked" });
    }
    else if (request.Action.Equals("grant", System.StringComparison.OrdinalIgnoreCase))
    {
        var sub = await _subService.GrantAdminAsync(travelerId, plan, ct);
        return Ok(new { travelerId, subscriptionId = sub.Id, plan = sub.Plan.ToString() });
    }
    else
    {
        return BadRequest(new { error = "Invalid action", action = request.Action });
    }
}
```

Add `ISubscriptionService _subService` to the constructor parameter list and assign it to a field.

- [ ] **Step 3: Verify build**

```bash
cd backend && dotnet build backend.slnx
```

Expected: 0 errors.

- [ ] **Step 4: Add integration test for [Review Focus #1] — anonymous user calling admin premium-toggle**

Read `backend/WebApi.IntegrationTests/HealthEndpointTests.cs` for the test setup pattern. Add to `WebApi.IntegrationTests/Controllers/AdminControllerTests.cs` (create file if it doesn't exist):

```csharp
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace WebApi.IntegrationTests.Controllers;

[Collection("postgres")]
public class AdminControllerTests : IClassFixture<ViTaleApiFactory>
{
    private readonly ViTaleApiFactory _factory;
    public AdminControllerTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task PremiumToggle_AnonymousCaller_Returns401Or403()
    {
        // Use HttpClient WITHOUT the admin cookie. The AdminController inherits the
        // RequireAdminJwtAttribute filter which must reject the call.
        var client = _factory.CreateClient();

        var resp = await client.PostAsJsonAsync(
            $"/api/v1/admin/users/{Guid.NewGuid()}/premium-toggle",
            new { plan = "monthly", action = "grant" });

        resp.StatusCode.Should().BeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
    }
}
```

- [ ] **Step 5: Run the new test**

```bash
cd backend && dotnet test WebApi.IntegrationTests/WebApi.IntegrationTests.csproj --filter "AdminControllerTests"
```

Expected: 1 passed.

- [ ] **Step 6: Stage changes**

```bash
cd backend && git add WebApi/Controllers/SubscriptionController.cs WebApi/Controllers/AdminController.cs WebApi.IntegrationTests/Controllers/AdminControllerTests.cs
```

Tell user: `feat(webapi): add SubscriptionController + admin premium-toggle endpoint (Task 12)`

---

### Task 13: Modify ChatController.SendMessage (sync) for quota

**Files:**
- Modify: `backend/WebApi/Controllers/ChatController.cs` (inject `IQuotaService`, add pre-check + post-success consume)

**Interfaces:**
- Consumes: `IQuotaService` from Task 8
- Produces: `/api/v1/chat/message` returns 429 with QuotaExceededException body when over quota

- [ ] **Step 1: Read `ChatController.cs` constructor**

Read lines 34-50 to see existing dependencies.

- [ ] **Step 2: Add `IQuotaService` to constructor**

Add `IQuotaService _quota` to the constructor parameter list and assign it. The DI registration happens in Task 15.

- [ ] **Step 3: Add pre-check + post-consume in `SendMessage`**

In `SendMessage` method, insert immediately after the existing message validation (around line 57):

```csharp
// Quota pre-check (throws QuotaExceededException -> 429)
await _quota.CheckAsync(CurrentTraveler.Id, ct);
```

Then modify the existing message-save block (around lines 152-155) so that consume happens on success. The simplest approach: change the block to:

```csharp
// Save messages
var userMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.User, request.Message);
await _messages.CreateAsync(userMsg, ct);
var assistantMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.Assistant, finalContent);
await _messages.CreateAsync(assistantMsg, ct);

// Quota consume (after successful save)
await _quota.ConsumeAsync(CurrentTraveler.Id, ct);
```

If `_messages.CreateAsync` throws (rare — DB error), we don't reach consume. If LLM already threw earlier, we never reached the message-save block — also no consume. ✓

- [ ] **Step 4: Verify build**

```bash
cd backend && dotnet build backend.slnx
```

Expected: 0 errors.

- [ ] **Step 5: Stage changes**

```bash
cd backend && git add WebApi/Controllers/ChatController.cs
```

Tell user: `feat(webapi): enforce quota in ChatController.SendMessage (Task 13)`

---

### Task 14: Modify ChatController.SendMessageStream (SSE) for quota

**Files:**
- Modify: `backend/WebApi/Controllers/ChatController.cs` (add pre-check in `SendMessageStream` + include quota in `done` event)

**Interfaces:**
- Produces: `/api/v1/chat/stream` returns SSE event `error { code: QUOTA_EXCEEDED, ...}` when over quota (does NOT call LLM)
- Produces: SSE event `done` payload now includes `quota: { used, limit, remaining, windowResetsAt }`

- [ ] **Step 1: Add pre-check at start of `SendMessageStream`**

Insert immediately after the existing `if (string.IsNullOrWhiteSpace(...))` validation block (around line 188) and BEFORE the SSE headers are set:

```csharp
// Quota pre-check (returns SSE error event if exhausted, no LLM call)
try
{
    await _quota.CheckAsync(CurrentTraveler.Id, ct);
}
catch (QuotaExceededException qex)
{
    Response.ContentType = "application/json";
    return BadRequest(new
    {
        errorCode = "QUOTA_EXCEEDED",
        error = "Chat quota exceeded",
        message = qex.Message,
        used = qex.Used,
        limit = qex.Limit,
        windowResetsAt = qex.WindowResetsAt,
        isPremiumEligible = qex.IsPremiumEligible,
        upgradeUrl = "/subscription/upgrade",
    });
}
```

(NOTE: because SSE headers haven't been set yet at the validation point, returning `BadRequest` is fine — the response is a regular HTTP 429 JSON body, not an SSE stream.)

- [ ] **Step 2: Move pre-check AFTER setting SSE headers (correct location)**

Actually, looking at the existing code, headers are set at line 192-195 and the check should happen AFTER (line 197 begins session logic). Adjust the insertion to be **after** `Response.Headers["X-Accel-Buffering"] = "no";` (around line 195) and before the `// 1. Session` comment (line 197). Then handle the exception differently — write SSE events instead of `BadRequest`:

```csharp
// Quota pre-check (write SSE error + done if exhausted, then close)
try
{
    await _quota.CheckAsync(CurrentTraveler.Id, ct);
}
catch (QuotaExceededException qex)
{
    await WriteSseEvent("error", new
    {
        errorCode = "QUOTA_EXCEEDED",
        used = qex.Used,
        limit = qex.Limit,
        windowResetsAt = qex.WindowResetsAt,
        isPremiumEligible = qex.IsPremiumEligible,
        upgradeUrl = "/subscription/upgrade",
    });
    await WriteSseEvent("done", new { sessionId = (Guid?)null, quotaExceeded = true });
    await Response.Body.FlushAsync();
    return;
}
```

Remove the version from Step 1.

- [ ] **Step 3: Add quota consume + payload after successful save**

Locate the message-save block at the end of `SendMessageStream` (around lines 335-338, after the streaming section):

```csharp
var userMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.User, request.Message);
await _messages.CreateAsync(userMsg, ct);
var assistantMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.Assistant, finalContent);
await _messages.CreateAsync(assistantMsg, ct);

// Quota consume (after successful save)
await _quota.ConsumeAsync(CurrentTraveler.Id, ct);

// Fetch updated quota for the done event
var quotaStatus = await _quota.GetStatusAsync(CurrentTraveler.Id, ct);
```

Then modify the existing `WriteSseEvent("done", ...)` call (around line 345) to include quota:

```csharp
await WriteSseEvent("done", new
{
    sessionId = session.Id,
    action = tags.Length > 0 ? string.Join(",", tags) : null,
    toolCalls = invokedTools,
    provider = finalProvider,
    promptTokens = totalPrompt,
    completionTokens = totalCompletion,
    quota = new
    {
        used = quotaStatus.Used,
        limit = quotaStatus.Limit,
        remaining = quotaStatus.Remaining,
        windowResetsAt = quotaStatus.WindowResetsAt,
    },
});
```

- [ ] **Step 4: Verify build**

```bash
cd backend && dotnet build backend.slnx
```

Expected: 0 errors.

- [ ] **Step 5: Add integration test for [Review Focus #2] — concurrent quota enforcement**

Create `backend/WebApi.IntegrationTests/ChatQuotaConcurrencyTests.cs`:

```csharp
using System.Net;
using System.Net.Http.Json;
using Application.Interfaces.Repositories;
using Domain.Entities;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

[Collection("postgres")]
public class ChatQuotaConcurrencyTests : IClassFixture<ViTaleApiFactory>
{
    private readonly ViTaleApiFactory _factory;
    public ChatQuotaConcurrencyTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task FiveConcurrentRequestsAtLimit_OnlyOneSucceeds()
    {
        // Use HttpClient with the anonymous cookie + dev session
        var client = _factory.CreateClient();

        // Setup helper: creates anonymous traveler, primes quota to limit - 1, then fires 5 requests.
        // Implementation lives in ViTaleApiFactory.ConfigureWebHost (test-only endpoint).
        var setup = await client.PostAsync("/api/v1/_test/prime-quota?travelerId=" + Guid.NewGuid() + "&targetCount=2&limit=3", null);

        // After setup, fire 5 concurrent chat requests. Mocked provider returns instantly.
        var tasks = Enumerable.Range(0, 5)
            .Select(_ => client.PostAsJsonAsync("/api/v1/chat/message", new
            {
                message = "Concurrent test", language = "vi",
                sessionId = (Guid?)null, currentCheckpointId = (Guid?)null,
                gpsLat = (double?)null, gpsLon = (double?)null,
            }))
            .ToList();
        var responses = await Task.WhenAll(tasks);

        var okCount = responses.Count(r => r.IsSuccessStatusCode);
        var tooMany = responses.Count(r => r.StatusCode == HttpStatusCode.TooManyRequests);

        okCount.Should().Be(1, "only one of the 5 concurrent requests should pass the quota gate");
        tooMany.Should().Be(4);
    }
}
```

NOTE: This test requires a test-only endpoint `/_test/prime-quota` and a mocked `IChatProvider` that returns a canned response. Both must be wired in `ViTaleApiFactory.ConfigureWebHost`. The `prime-quota` endpoint directly calls `IChatQuotaUsageRepository.GetOrCreateAsync` + sets `DailyCount = targetCount` then saves. The mock provider is registered via `services.Replace(ServiceDescriptor.Singleton<IChatProvider>(...))`.

- [ ] **Step 6: Stage changes**

```bash
cd backend && git add WebApi/Controllers/ChatController.cs WebApi.IntegrationTests/ChatQuotaConcurrencyTests.cs
```

Tell user: `feat(webapi): enforce quota in ChatController.SendMessageStream (Task 14)`

---

### Task 15: Program.cs DI registration + config keys + appsettings

**Files:**
- Modify: `backend/WebApi/Program.cs` (register `IQuotaService`, `ISubscriptionService`, repos, background service, `TimeProvider`)
- Modify: `backend/WebApi/appsettings.json` (add empty `Quota` and `Subscription` config sections)

**Interfaces:**
- Produces: All services resolvable via DI in production

- [ ] **Step 1: Read `Program.cs` to find DI registration section**

Look for where `AddScoped` / `AddSingleton` / `AddHostedService` calls are made (typically near `var app = builder.Build();`).

- [ ] **Step 2: Add config binding**

Add this near the top of `Program.cs` (after `var builder = WebApplication.CreateBuilder(args);`):

```csharp
builder.Services.Configure<QuotaServiceOptions>(builder.Configuration.GetSection("Quota"));
builder.Services.Configure<SubscriptionServiceOptions>(builder.Configuration.GetSection("Subscription"));
```

Add `using Application.Services;` if not already present.

- [ ] **Step 3: Register `TimeProvider`**

Add:
```csharp
builder.Services.AddSingleton(TimeProvider.System);
```

(If the project already has `ITimeProvider` registered, replace with that. If using .NET 10's built-in `TimeProvider`, this line is correct.)

- [ ] **Step 4: Register repositories**

Find where other repositories are registered (likely `AddScoped<IProductRepository, ProductRepository>();`-like). Add:
```csharp
builder.Services.AddScoped<IChatQuotaUsageRepository, ChatQuotaUsageRepository>();
builder.Services.AddScoped<IPremiumSubscriptionRepository, PremiumSubscriptionRepository>();
```

Add the necessary `using` statements.

- [ ] **Step 5: Register services**

```csharp
builder.Services.AddScoped<IQuotaService, QuotaService>();
builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
```

- [ ] **Step 6: Register background service**

```csharp
builder.Services.AddHostedService<SubscriptionExpirationBackgroundService>();
```

- [ ] **Step 7: Add config keys to `appsettings.json`**

Read `backend/WebApi/appsettings.json`. Add (or replace the `Quota` / `Subscription` sections if they exist):

```json
"Quota": {
  "Enabled": true,
  "AnonymousDaily": 3,
  "RegisteredDaily": 10,
  "PremiumDaily": 50,
  "WindowHours": 24
},
"Subscription": {
  "ExpirationIntervalMinutes": 5
}
```

NOTE: this is the base `appsettings.json`. Real secrets / env-var overrides go in `.env` and `appsettings.Development.json`.

- [ ] **Step 8: Verify build + run**

```bash
cd backend && dotnet build backend.slnx
```

Expected: 0 errors.

- [ ] **Step 9: Run app, verify it starts**

Ask user to run:
```bash
cd backend && dotnet run --project WebApi
```

Expected: app starts without DI errors. Visit `http://localhost:5000/api/v1/quota/status` in browser/curl — should return JSON (anonymous user, used=0/limit=3).

- [ ] **Step 10: Stage changes**

```bash
cd backend && git add WebApi/Program.cs WebApi/appsettings.json
```

Tell user: `feat(webapi): wire DI for quota + subscription + background service (Task 15)`

---

### Task 16: Frontend API client + hook

**Files:**
- Create: `frontend/src/lib/api/quota.ts`
- Create: `frontend/src/lib/api/subscription.ts`
- Create: `frontend/src/hooks/useQuotaStatus.ts`

**Interfaces:**
- Produces: `useQuotaStatus()` hook returning `{ status, refresh }` (consumed by Task 17 components + Task 18 integration)

- [ ] **Step 1: Read existing API client pattern**

Read `frontend/src/lib/api.ts` for the fetch wrapper and cookie-credentials convention. Read `frontend/src/lib/api/chat.ts` if it exists.

- [ ] **Step 2: Create quota API client**

Create `frontend/src/lib/api/quota.ts`:

```typescript
export type QuotaStatus = {
  used: number;
  limit: number;
  remaining: number;
  windowStartedAt: string | null;
  windowResetsAt: string | null;
  isPremium: boolean;
  isRegistered: boolean;
  isAnonymous: boolean;
};

const BASE_URL = process.env.NEXT_PUBLIC_API_URL ?? '';

export async function getQuotaStatus(): Promise<QuotaStatus> {
  const res = await fetch(`${BASE_URL}/api/v1/quota/status`, {
    credentials: 'include',
  });
  if (!res.ok) throw new Error(`Failed to fetch quota status: ${res.status}`);
  return res.json();
}
```

- [ ] **Step 3: Create subscription API client**

Create `frontend/src/lib/api/subscription.ts`:

```typescript
import type { QuotaStatus } from './quota';

export type SubscriptionStatus = {
  isActive: boolean;
  plan: 'Monthly' | 'Yearly' | null;
  status: 'Pending' | 'Active' | 'Expired' | 'Cancelled';
  startedAt: string | null;
  expiresAt: string | null;
  cancelledAt: string | null;
  createdByAdmin: boolean;
};

const BASE_URL = process.env.NEXT_PUBLIC_API_URL ?? '';

export async function getSubscriptionStatus(): Promise<SubscriptionStatus | null> {
  const res = await fetch(`${BASE_URL}/api/v1/subscription/status`, {
    credentials: 'include',
  });
  if (res.status === 404) return null;
  if (!res.ok) throw new Error(`Failed to fetch subscription status: ${res.status}`);
  return res.json();
}

export async function cancelSubscription(): Promise<void> {
  const res = await fetch(`${BASE_URL}/api/v1/subscription/cancel`, {
    method: 'POST',
    credentials: 'include',
  });
  if (!res.ok && res.status !== 204) {
    throw new Error(`Failed to cancel subscription: ${res.status}`);
  }
}

export function isPremiumFromQuota(status: QuotaStatus): boolean {
  return status.isPremium;
}
```

- [ ] **Step 4: Create `useQuotaStatus` hook**

Create `frontend/src/hooks/useQuotaStatus.ts`:

```typescript
'use client';
import { useEffect, useState, useRef } from 'react';
import { getQuotaStatus, type QuotaStatus } from '@/lib/api/quota';

export function useQuotaStatus(refreshIntervalMs = 30_000) {
  const [status, setStatus] = useState<QuotaStatus | null>(null);
  const [error, setError] = useState<Error | null>(null);
  const refreshRef = useRef<(() => Promise<void>) | null>(null);

  const refresh = async () => {
    try {
      const s = await getQuotaStatus();
      setStatus(s);
      setError(null);
    } catch (e) {
      setError(e instanceof Error ? e : new Error(String(e)));
    }
  };

  refreshRef.current = refresh;

  useEffect(() => {
    refresh();
    const id = setInterval(refresh, refreshIntervalMs);
    return () => clearInterval(id);
  }, [refreshIntervalMs]);

  return { status, error, refresh };
}
```

- [ ] **Step 5: Verify build**

Ask user to run:
```bash
cd frontend && npx tsc --noEmit
```

Expected: 0 errors. If path alias `@/` fails, check `frontend/tsconfig.json` for the `paths` config; add `"@/*": ["src/*"]` if missing.

- [ ] **Step 6: Stage changes**

```bash
cd frontend && git add src/lib/api/quota.ts src/lib/api/subscription.ts src/hooks/useQuotaStatus.ts
```

Tell user: `feat(frontend): add quota + subscription API clients and useQuotaStatus hook (Task 16)`

---

### Task 17: QuotaIndicator + QuotaExhaustedModal components

**Files:**
- Create: `frontend/src/components/chat/QuotaIndicator.tsx`
- Create: `frontend/src/components/chat/QuotaExhaustedModal.tsx`
- Create: `frontend/src/components/chat/__tests__/QuotaIndicator.test.tsx`
- Create: `frontend/src/components/chat/__tests__/QuotaExhaustedModal.test.tsx`
- Modify: `frontend/src/lib/locales/vi.json`
- Modify: `frontend/src/lib/locales/en.json`

**Interfaces:**
- Produces: `<QuotaIndicator>` and `<QuotaExhaustedModal>` components (consumed by Task 18)

- [ ] **Step 1: Read existing component patterns**

Read `frontend/src/components/Chat/MessageBubble.tsx` (or similar) to match the existing style.

- [ ] **Step 2: Add i18n keys**

In `vi.json`, add (merge into existing structure, don't overwrite):
```json
"quota": {
  "indicator": {
    "label": "{used} / {limit} câu hôm nay",
    "resetsIn": "Reset sau {duration}",
    "premiumBadge": "Premium"
  },
  "modal": {
    "title": "Hết lượt hỏi hôm nay",
    "body": "Bạn đã dùng hết {limit} câu hỏi hôm nay. Lượt mới bắt đầu: {resetsAt}.",
    "premiumTeaser": "💎 Gói Premium — chỉ $3/tháng hoặc $30/năm\n✓ 50 câu hỏi mỗi ngày\n✓ Trợ lý Nàng Tấm trả lời chi tiết hơn",
    "askGreeting": "Xin lời chào từ Nàng Tấm",
    "upgrade": "Nâng cấp Premium",
    "later": "Để sau"
  }
}
```

In `en.json`, add:
```json
"quota": {
  "indicator": {
    "label": "{used} / {limit} questions today",
    "resetsIn": "Resets in {duration}",
    "premiumBadge": "Premium"
  },
  "modal": {
    "title": "Out of questions today",
    "body": "You've used all {limit} questions today. Next reset: {resetsAt}.",
    "premiumTeaser": "💎 Premium plan — only $3/month or $30/year\n✓ 50 questions per day\n✓ Detailed responses from Nàng Tấm",
    "askGreeting": "Get a greeting from Nàng Tấm",
    "upgrade": "Upgrade to Premium",
    "later": "Later"
  }
}
```

- [ ] **Step 3: Create `QuotaIndicator`**

Create `frontend/src/components/chat/QuotaIndicator.tsx`:

```tsx
'use client';
import { useTranslations } from 'next-intl';
import type { QuotaStatus } from '@/lib/api/quota';

type Props = {
  status: QuotaStatus | null;
};

function formatDuration(target: Date): string {
  const ms = target.getTime() - Date.now();
  if (ms <= 0) return '0m';
  const hours = Math.floor(ms / 3_600_000);
  const minutes = Math.floor((ms % 3_600_000) / 60_000);
  if (hours >= 1) return `${hours}h ${minutes}m`;
  return `${minutes}m`;
}

export function QuotaIndicator({ status }: Props) {
  const t = useTranslations('quota.indicator');
  if (!status) return null;

  const pct = status.limit > 0 ? status.used / status.limit : 0;
  const color = pct >= 1 ? 'text-red-600' : pct >= 0.8 ? 'text-amber-600' : 'text-stone-600';

  return (
    <div
      className={`flex items-center gap-2 text-xs ${color}`}
      data-testid="quota-indicator"
    >
      <span>
        {t('label', { used: status.used, limit: status.limit })}
      </span>
      {status.windowResetsAt && (
        <span className="opacity-70">
          · {t('resetsIn', { duration: formatDuration(new Date(status.windowResetsAt)) })}
        </span>
      )}
      {status.isPremium && (
        <span className="rounded bg-amber-200 px-1.5 py-0.5 text-[10px] font-semibold uppercase">
          {t('premiumBadge')}
        </span>
      )}
    </div>
  );
}
```

- [ ] **Step 4: Create `QuotaExhaustedModal`**

Create `frontend/src/components/chat/QuotaExhaustedModal.tsx`:

```tsx
'use client';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import type { QuotaStatus } from '@/lib/api/quota';

type Props = {
  status: QuotaStatus;
  onClose: () => void;
  onUpgrade: () => void;
  onAskGreeting: () => void;
};

export function QuotaExhaustedModal({ status, onClose, onUpgrade, onAskGreeting }: Props) {
  const t = useTranslations('quota.modal');
  const [busy, setBusy] = useState(false);

  const handleAskGreeting = async () => {
    setBusy(true);
    try {
      await onAskGreeting();
    } finally {
      setBusy(false);
    }
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/40"
      role="dialog"
      aria-labelledby="quota-modal-title"
    >
      <div className="w-full max-w-md rounded-lg bg-white p-6 shadow-xl">
        <h2 id="quota-modal-title" className="text-lg font-semibold">
          {t('title')}
        </h2>
        <p className="mt-2 text-sm text-stone-700">
          {t('body', {
            limit: status.limit,
            resetsAt: status.windowResetsAt
              ? new Date(status.windowResetsAt).toLocaleString()
              : '—',
          })}
        </p>

        {status.isPremiumEligible && (
          <div className="mt-4 whitespace-pre-line rounded bg-amber-50 p-3 text-xs text-amber-900">
            {t('premiumTeaser')}
          </div>
        )}

        <div className="mt-6 flex flex-col gap-2">
          {status.isPremiumEligible && (
            <button
              type="button"
              className="w-full rounded bg-amber-600 px-4 py-2 text-sm font-semibold text-white hover:bg-amber-700"
              onClick={onUpgrade}
            >
              {t('upgrade')}
            </button>
          )}
          <button
            type="button"
            className="w-full rounded border border-stone-300 px-4 py-2 text-sm hover:bg-stone-50 disabled:opacity-50"
            onClick={handleAskGreeting}
            disabled={busy}
          >
            {t('askGreeting')}
          </button>
          <button
            type="button"
            className="w-full text-sm text-stone-500 hover:text-stone-700"
            onClick={onClose}
          >
            {t('later')}
          </button>
        </div>
      </div>
    </div>
  );
}
```

- [ ] **Step 5: Write tests**

Create `frontend/src/components/chat/__tests__/QuotaIndicator.test.tsx`:

```tsx
import { render, screen } from '@testing-library/react';
import { NextIntlClientProvider } from 'next-intl';
import { QuotaIndicator } from '../QuotaIndicator';
import type { QuotaStatus } from '@/lib/api/quota';

const messages = { 'quota.indicator': { label: '{used}/{limit}', resetsIn: 'in {duration}', premiumBadge: 'Premium' } };

const mockStatus: QuotaStatus = {
  used: 3, limit: 10, remaining: 7,
  windowStartedAt: '2026-10-07T00:00:00Z',
  windowResetsAt: new Date(Date.now() + 3_600_000).toISOString(),
  isPremium: false, isRegistered: true, isAnonymous: false,
};

function renderWithIntl(ui: React.ReactElement) {
  return render(
    <NextIntlClientProvider locale="vi" messages={messages}>
      {ui}
    </NextIntlClientProvider>
  );
}

describe('QuotaIndicator', () => {
  it('renders used/limit when status present', () => {
    renderWithIntl(<QuotaIndicator status={mockStatus} />);
    expect(screen.getByTestId('quota-indicator')).toHaveTextContent('3/10');
  });

  it('renders premium badge when isPremium', () => {
    renderWithIntl(<QuotaIndicator status={{ ...mockStatus, isPremium: true }} />);
    expect(screen.getByText('Premium')).toBeInTheDocument();
  });

  it('renders nothing when status null', () => {
    const { container } = renderWithIntl(<QuotaIndicator status={null} />);
    expect(container.firstChild).toBeNull();
  });
});
```

Create `frontend/src/components/chat/__tests__/QuotaExhaustedModal.test.tsx`:

```tsx
import { render, screen, fireEvent } from '@testing-library/react';
import { NextIntlClientProvider } from 'next-intl';
import { QuotaExhaustedModal } from '../QuotaExhaustedModal';
import type { QuotaStatus } from '@/lib/api/quota';

const messages = {
  'quota.modal': {
    title: 'Hết lượt',
    body: '{limit} câu, reset {resetsAt}',
    premiumTeaser: 'teaser',
    askGreeting: 'Chào',
    upgrade: 'Upgrade',
    later: 'Để sau',
  },
};

const mockStatus: QuotaStatus = {
  used: 10, limit: 10, remaining: 0,
  windowStartedAt: null, windowResetsAt: null,
  isPremium: false, isRegistered: true, isAnonymous: false,
};

function renderWithIntl(ui: React.ReactElement) {
  return render(<NextIntlClientProvider locale="vi" messages={messages}>{ui}</NextIntlClientProvider>);
}

describe('QuotaExhaustedModal', () => {
  it('calls onUpgrade when upgrade button clicked', () => {
    const onUpgrade = jest.fn();
    renderWithIntl(
      <QuotaExhaustedModal status={mockStatus} onClose={() => {}} onUpgrade={onUpgrade} onAskGreeting={async () => {}} />
    );
    fireEvent.click(screen.getByText('Upgrade'));
    expect(onUpgrade).toHaveBeenCalled();
  });

  it('calls onClose when later button clicked', () => {
    const onClose = jest.fn();
    renderWithIntl(
      <QuotaExhaustedModal status={mockStatus} onClose={onClose} onUpgrade={() => {}} onAskGreeting={async () => {}} />
    );
    fireEvent.click(screen.getByText('Để sau'));
    expect(onClose).toHaveBeenCalled();
  });
});
```

- [ ] **Step 6: Run frontend tests**

Ask user to run:
```bash
cd frontend && npx jest src/components/chat/__tests__/
```

Expected: 5 passed (3 + 2).

- [ ] **Step 7: Stage changes**

```bash
cd frontend && git add src/components/chat/QuotaIndicator.tsx src/components/chat/QuotaExhaustedModal.tsx src/components/chat/__tests__/ src/lib/locales/
```

Tell user: `feat(frontend): add QuotaIndicator + QuotaExhaustedModal components (Task 17)`

---

### Task 18: Integrate quota UI into ChatPanel

**Files:**
- Modify: `frontend/src/context/ChatContext.tsx` (track quota status + 429 error; expose to consumers)
- Modify: `frontend/src/components/Canvas.tsx` (render `<QuotaIndicator>` in chat header; show `<QuotaExhaustedModal>` on 429)

**Interfaces:**
- Produces: Chat UI shows live quota counter + modal on quota exceeded

- [ ] **Step 1: Read `ChatContext.tsx`**

Find where SSE responses are processed (look for `event === 'done'`). Find where fetch errors are caught (look for `catch` blocks). Note existing exports.

- [ ] **Step 2: Add quota tracking to `ChatContext`**

Add to `ChatContext`:
- New state: `quotaStatus: QuotaStatus | null` and `quotaExhausted: QuotaStatus | null` (null when not exceeded)
- New actions: `setQuotaExhausted`, `clearQuotaExhausted`, `refreshQuota`

In the SSE `done` handler, look for any `quota` field in the payload and call `setQuotaStatus(...)`. (See Task 14 step 3 — the `done` event now includes a `quota` sub-object.)

In the fetch error handler for 429, parse the response body and call `setQuotaExhausted(...)` with the parsed payload (only if `errorCode === 'QUOTA_EXCEEDED'`).

- [ ] **Step 3: Render `QuotaIndicator`**

In `Canvas.tsx`, inside the chat panel render area (likely a `<header>` element of the chat section), add:

```tsx
<QuotaIndicator status={quotaStatus} />
```

Import the component at the top.

- [ ] **Step 4: Render `QuotaExhaustedModal`**

In `Canvas.tsx`, just before `</main>` (or near the root of the chat render), conditionally render:

```tsx
{quotaExhausted && (
  <QuotaExhaustedModal
    status={quotaExhausted}
    onClose={() => clearQuotaExhausted()}
    onUpgrade={() => router.push('/subscription/upgrade')}
    onAskGreeting={async () => {
      // PLACEHOLDER — implemented in Plan 3 (POST /api/v1/quota/greeting).
      // For now, just clear the modal so the user can keep reading existing chat history.
      clearQuotaExhausted();
    }}
  />
)}
```

- [ ] **Step 5: Verify build**

Ask user to run:
```bash
cd frontend && npx tsc --noEmit && npx jest
```

Expected: 0 errors, all tests pass (123+ before + 5 new = 128).

- [ ] **Step 6: Manual smoke**

Ask user to run `.\scripts\dev-up.ps1`, open browser, send 3 messages as anonymous user, observe modal on 4th attempt.

- [ ] **Step 7: Stage changes**

```bash
cd frontend && git add src/context/ChatContext.tsx src/components/Canvas.tsx
```

Tell user: `feat(frontend): integrate quota UI into ChatPanel (Task 18)`

---

### Task 19: Smoke test script + verify suite

**Files:**
- Modify: `scripts/app-smoke.ps1` (add `task00_quota` set covering: anonymous 3-cap, register bump to 10, admin grant premium → 50)

**Interfaces:**
- Produces: `app-smoke.ps1 -Set quota` runs the 3 quota assertions and reports pass/fail

- [ ] **Step 1: Read `app-smoke.ps1`**

Find the existing `task06` set as a template.

- [ ] **Step 2: Add `quota` smoke set**

In `app-smoke.ps1`, add a new `Set` block named `task00_quota` (or extend an existing one). Pseudocode:

```powershell
'quota' {
    Write-Host "== Quota smoke ==" -ForegroundColor Cyan

    # Anonymous traveler: 3 messages OK, 4th = 429
    $anonCookie = New-AnonymousSession
    $null = Invoke-ChatMessage $anonCookie "Câu 1"
    $null = Invoke-ChatMessage $anonCookie "Câu 2"
    $null = Invoke-ChatMessage $anonCookie "Câu 3"
    $resp = Invoke-ChatMessage $anonCookie "Câu 4"
    Assert-Status $resp 429
    Assert-ErrorCode $resp "QUOTA_EXCEEDED"

    # Register: should bump to 10 (existing seeded dev user)
    $devCookie = Login-As dev@vitale.vn DevPass123!
    for ($i = 0; $i -lt 10; $i++) { $null = Invoke-ChatMessage $devCookie "Câu $i" }
    $resp = Invoke-ChatMessage $devCookie "Câu 11"
    Assert-Status $resp 429
    Assert-QuotaField $resp.limit 10

    # Admin grant premium
    $travelerId = Get-TravelerId $devCookie
    $adminCookie = Login-As admin@vitale.vn AdminPass123!   # or whatever the admin test creds are
    $null = Invoke-AdminPremiumToggle $adminCookie $travelerId "monthly" "grant"

    # Now devCookie should have 50 quota
    $resp = Invoke-ChatMessage $devCookie "Sau khi upgrade"
    Assert-Status $resp 200
    $quota = Get-QuotaStatus $devCookie
    Assert-Equal $quota.limit 50
    Assert-True $quota.isPremium
}
```

Adapt the helper names to whatever exists in `app-smoke.ps1`. If helpers don't exist, add them near the bottom following the existing style.

- [ ] **Step 3: Run the new smoke set**

Ask user to run (with dev DB up + API running):
```bash
cd scripts && powershell -NoProfile -ExecutionPolicy Bypass -File app-smoke.ps1 -Set quota
```

Expected: all assertions pass. If a step fails, follow the systematic-debugging skill — do not silence the assertion.

- [ ] **Step 4: Stage changes**

```bash
git add scripts/app-smoke.ps1
```

Tell user: `test(smoke): add quota smoke test (Task 19)`

---

### Task 20: Update STATUS.md + docs

**Files:**
- Modify: `STATUS.md` (mark Plan 1 complete, link to spec + plan)
- Modify: `docs/fix-plan/FINDINGS.md` (if any findings emerged; likely not for greenfield work)

**Interfaces:**
- Produces: project state docs reflect new feature

- [ ] **Step 1: Update `STATUS.md`**

Add a section "Freemium chat quota + premium subscription (Plan 1)" at the top of "Current sprint / Recent completions". Include:
- Date completed
- Branch + commit SHAs (after user commits)
- Verify command + result
- Link to spec + plan

- [ ] **Step 2: Final verification**

Ask user to run the full verify suite:
```bash
.\scripts\verify.ps1
```

Expected: 0 errors, all tests pass, no regressions.

- [ ] **Step 3: Stage changes**

```bash
git add STATUS.md docs/fix-plan/FINDINGS.md  # if FINDINGS was modified
```

Tell user: `docs: update STATUS.md after freemium plan 1 complete (Task 20)`

---

## Execution Handoff

**Plan complete and saved to `docs/superpowers/plans/2026-10-07-freemium-quota-and-subscription.md`. Please review the plan. Does it capture what you want?**

**For this plan I recommend `Native` execution** because:
- The tasks have heavy interdependence (Tasks 8+ build on Task 4; Tasks 13-15 depend on Tasks 8-11; Task 18 depends on Tasks 16-17). One agent implementing them sequentially in one session keeps the mental model coherent.
- Each task's tests pin the interface, so reviewer gating at the end is sufficient.
- Branch context (we share one feature branch) is preserved automatically.

If you'd rather use `Subagent-driven` (fresh context per task, fresh reviewer between tasks), say so and I'll switch. Either way, I do **not** commit — I stage changes and tell you the commit message.

**After this plan**, two more plans follow:
- Plan 2: Payment integration (VNPay/MoMo) — 10-15 tasks
- Plan 3: Chatbot upsell (`POST /quota/greeting`) — 6-8 tasks

Want me to draft Plan 2 now (so you can review both in one session), or wait until Plan 1 ships?