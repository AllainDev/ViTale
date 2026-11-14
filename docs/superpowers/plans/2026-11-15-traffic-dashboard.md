# Trang Traffic trong admin — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Trang `/admin/traffic` (Admin + Manager) hiển thị lưu lượng người thật, thiết bị, quốc gia và chat theo thời gian bằng biểu đồ đường / cột chồng kiểu Cloudflare.

**Architecture:** Trình duyệt gửi sự kiện `page_view` (kèm mã khách ẩn danh trong localStorage) qua `track()` có sẵn → `EventsController` phân tích User-Agent ở server và lưu vào `analytics_events` (giữ vĩnh viễn). Chat ghi sự kiện phía server (`chat_ask`, `chat_limit`) trong `ChatQuotaService`. `TrafficReportService` gom bằng SQL theo giờ/ngày giờ VN; `GET /api/v1/admin/traffic` trả mọi chuỗi; trang admin vẽ bằng recharts.

**Tech Stack:** .NET 10, EF Core 9.0.6, Npgsql 9.0.4, PostgreSQL 16, xUnit + FluentAssertions 7.0.0; Next.js 16.2.9, React 19, Tailwind 4, recharts 3.9, Jest 30.

**Spec:** `docs/superpowers/specs/2026-11-14-traffic-dashboard-design.md` (đọc cả §11b).

## Global Constraints

- Chạy theo `docs/QUY-TRINH.md`; commit thẳng `main`, author `AllainDev <blablovcl@gmail.com>`, **không** dòng Co-Authored-By, **không push**.
- Không nâng version package; **không thêm thư viện** (recharts đã có).
- Cột DB đặt `HasColumnName("snake_case")`; Id mới `Guid.CreateVersion7()`; `Application` không tham chiếu EF; không sửa migration đã commit.
- Không lưu IP, không lưu chuỗi User-Agent thô, không lưu nội dung chat. Props ≤ 40 ký tự (luật hiện có của `AnalyticsEvent`).
- **Không xoá** `analytics_events` theo tuổi (chủ dự án: "ko xóa").
- **Không có bot** trên trang; không ghi log request phía server.
- Không đổi link QR `/scan#t=`, `DOLL_TOKEN_HMAC_SECRET`, định dạng token — và **token QR trong `#t=` không bao giờ được gửi lên** sự kiện.
- Trang admin chỉ tiếng Việt (như các trang admin hiện có). Câu mới trong `/privacy` có cả vi + en.
- Giờ hiển thị và bucket: giờ VN (UTC+7, không DST) như `ReportsController`.
- Next.js 16: đọc `frontend/node_modules/next/dist/docs/` trước khi viết code Next.
- Bash tool là Git Bash; `.ps1` chạy qua `powershell -NoProfile -ExecutionPolicy Bypass -File …`. Docker Desktop phải chạy trước khi chạy integration test (L-020).
- Test đẩy bộ đếm toàn hệ thống phải trả lại giá trị trong `finally` (L-027).

## Review Focus

1. **Trình duyệt chặn storage (private mode / Safari ITP)** — `visitorId()` ném ⇒ vẫn gửi `page_view` không có visitor, app không lỗi; báo cáo đếm lượt xem nhưng không tính vào người dùng duy nhất. Test ở Task 7.
2. **Ranh giới ngày giờ VN** — sự kiện lúc 17:30 UTC (= 00:30 VN hôm sau) phải rơi vào ngày VN hôm sau. Test ở Task 6.
3. **Khoảng không có dữ liệu** — mọi chuỗi đủ bucket, giá trị 0, không chia cho 0; trang hiện số 0 và "—" cho % thay đổi. Test ở Task 6 và Task 8.
4. **Client giả mạo sự kiện server** — `POST /events` với `chat_ask` / `chat_limit` ⇒ 400, không thổi phồng số chat. Test ở Task 1 (domain) và Task 3 (HTTP).
5. **Đường dẫn chứa token / query / quá dài** — `/scan#t=ABC…`, `/vi/discover?x=1` ⇒ chỉ gửi `/scan`, `/discover`; route admin không gửi gì. Test ở Task 7.

---

## File map

| File | Trách nhiệm |
|---|---|
| `backend/Domain/Entities/AnalyticsEvent.cs` | thêm `VisitorId`, tên/khoá mới, `CreateServer` |
| `backend/Infrastructure/Persistence/ApplicationDbContext.cs` | map `visitor_id` |
| `backend/Infrastructure/Migrations/<ts>_TrafficAnalytics.cs` | cột + backfill chat cũ |
| `backend/Application/Services/UserAgentParser.cs` (mới) | UA → device / os / browser |
| `backend/WebApi/Controllers/EventsController.cs` | nhận `visitorId`, gắn device/os/browser |
| `backend/Application/DTOs/Chat/ChatQuotaDto.cs` | `ChatTicket.Tier`, `TravelerId` gán được |
| `backend/Infrastructure/Services/ChatQuotaService.cs` | ghi `chat_ask` / `chat_limit` |
| `backend/WebApi/Controllers/ChatController.cs` | gán traveler id khách mới vào ticket |
| `backend/Infrastructure/Services/MaintenanceCleanupService.cs` | bỏ xoá 90 ngày |
| `backend/Infrastructure/Services/AccountDataEraser.cs` | gỡ `traveler_id` khỏi sự kiện |
| `backend/WebApi/Controllers/Admin/ReportsController.cs` | Insights chỉ đọc sự kiện phễu |
| `backend/Application/DTOs/Admin/TrafficDtos.cs` (mới) | DTO trả về |
| `backend/Infrastructure/Services/TrafficReportService.cs` (mới) | SQL gom |
| `backend/WebApi/Controllers/Admin/TrafficController.cs` (mới) | endpoint |
| `frontend/src/lib/analytics.ts` | `visitorId`, `normalizePath`, `trackPageView` |
| `frontend/src/components/site/PageViewTracker.tsx` (mới) | gửi khi đổi route |
| `frontend/src/lib/adminTraffic.ts` (mới) | client API + nhãn |
| `frontend/src/components/admin/traffic/*` (mới) | `TrafficKpi`, `AreaTimeChart`, `StackedTimeChart`, `RankList`, `TrafficDashboard` |
| `frontend/src/app/admin/traffic/page.tsx` (mới) | trang |
| `frontend/src/components/admin/adminNav.ts`, `AdminSidebar.tsx` | mục menu |
| `frontend/src/app/privacy/page.tsx` | câu thống kê ẩn danh |

---

### Task 1: AnalyticsEvent — visitor id, tên mới, sự kiện chỉ-server, migration + backfill

**Files:**
- Modify: `backend/Domain/Entities/AnalyticsEvent.cs`
- Modify: `backend/Infrastructure/Persistence/ApplicationDbContext.cs:1178-1191`
- Create: migration `TrafficAnalytics` (sinh bằng `dotnet ef`)
- Test: `backend/Domain.Tests/Entities/AnalyticsEventTests.cs` (mới)

**Interfaces:**
- Produces:
  - `AnalyticsEvent.VisitorId : string?` (≤ 64 ký tự, cột `visitor_id`, index `idx_analytics_events_name_created_visitor` trên `(name, created_at, visitor_id)`).
  - `AllowedNames` thêm `"page_view"`. `AllowedPropKeys` thêm `"path"`, `"os"`, `"browser"`, `"screen"`.
  - `public static readonly IReadOnlySet<string> ServerNames = { "chat_ask", "chat_limit" }` — **không** nằm trong `AllowedNames`.
  - `TryCreate(name, sessionId, travelerId, lang, country, props, now, string? visitorId = null)` — tham số mới cuối, `Clip(visitorId, 64)`.
  - `public static AnalyticsEvent CreateServer(string name, Guid? travelerId, IDictionary<string, string?> props, DateTime now)` — ném `ArgumentException` nếu `name` ∉ `ServerNames`; `SessionId = "server"`; props lọc theo cùng luật ≤ 40 ký tự, khoá cho phép riêng `{"tier","code"}`.

- [ ] **Step 1: Viết test domain**

```csharp
public class AnalyticsEventTests
{
    static readonly DateTime Now = new(2026, 11, 15, 1, 0, 0, DateTimeKind.Utc);

    [Fact] public void PageView_KeepsVisitorAndNewProps()
    {
        var e = AnalyticsEvent.TryCreate("page_view", "s1", null, "vi", "VN",
            new Dictionary<string, string?> { ["path"] = "/discover", ["os"] = "ios", ["browser"] = "zalo", ["screen"] = "390x844", ["evil"] = "x" },
            Now, visitorId: "v-123")!;
        e.VisitorId.Should().Be("v-123");
        e.ReadProps().Should().BeEquivalentTo(new Dictionary<string, string> { ["path"] = "/discover", ["os"] = "ios", ["browser"] = "zalo", ["screen"] = "390x844" });
    }

    [Theory, InlineData("chat_ask"), InlineData("chat_limit")]
    public void ClientCannotSendServerEvents(string name) =>
        AnalyticsEvent.TryCreate(name, "s1", null, null, null, null, Now).Should().BeNull();

    [Fact] public void CreateServer_SetsTierAndCode_AndRejectsClientNames()
    {
        var t = Guid.CreateVersion7();
        var e = AnalyticsEvent.CreateServer("chat_limit", t, new Dictionary<string, string?> { ["tier"] = "guest", ["code"] = "GUEST_LIMIT_REACHED" }, Now);
        e.TravelerId.Should().Be(t);
        e.SessionId.Should().Be("server");
        e.ReadProps()["code"].Should().Be("GUEST_LIMIT_REACHED");
        FluentActions.Invoking(() => AnalyticsEvent.CreateServer("page_view", t, new Dictionary<string, string?>(), Now)).Should().Throw<ArgumentException>();
    }

    [Fact] public void VisitorId_IsClippedTo64() =>
        AnalyticsEvent.TryCreate("page_view", "s", null, null, null, null, Now, new string('a', 100))!.VisitorId!.Length.Should().Be(64);
}
```

- [ ] **Step 2: Chạy, thấy FAIL** — `cd backend && dotnet test Domain.Tests --filter AnalyticsEventTests` ⇒ lỗi biên dịch (`VisitorId`, `CreateServer` chưa có).

- [ ] **Step 3: Sửa `AnalyticsEvent.cs`** theo Interfaces. Lưu ý: `"code"` dài nhất là `CHAT_DAILY_LIMIT_REACHED` (24 ký tự) — vừa luật 40.

- [ ] **Step 4: Map cột** trong `ApplicationDbContext`: `e.Property(x => x.VisitorId).HasColumnName("visitor_id").HasMaxLength(64);` + `e.HasIndex(x => new { x.Name, x.CreatedAt, x.VisitorId }).HasDatabaseName("idx_analytics_events_name_created_visitor");`

- [ ] **Step 5: Sinh migration** — `cd backend && dotnet ef migrations add TrafficAnalytics --project Infrastructure --startup-project WebApi`. Trong `Up` của file VỪA sinh (chưa commit ⇒ được sửa), **sau** lệnh thêm cột, thêm backfill chat cũ (spec §11b) bằng `migrationBuilder.Sql(...)`:

```sql
INSERT INTO analytics_events (id, name, traveler_id, session_id, props, created_at)
SELECT gen_random_uuid(), 'chat_ask', s.traveler_id, 'backfill', '{"tier":"unknown"}'::jsonb, m.created_at
FROM chat_messages m JOIN chat_sessions s ON s.id = m.session_id
WHERE m.role = 'User';
```
`Down`: `DELETE FROM analytics_events WHERE name = 'chat_ask' AND session_id = 'backfill';` rồi bỏ cột/index. Trước khi viết, đối chiếu tên cột thật (L-015): `docker exec vitale_db psql -U postgres -d vitale_db -c "\d chat_messages"` — `role` lưu chữ `User`/`Assistant` (`HasConversion(v => v.ToString())`).

- [ ] **Step 6: Chạy test** — `dotnet test Domain.Tests --filter AnalyticsEventTests` ⇒ PASS; `dotnet build backend.slnx` ⇒ 0 error.

- [ ] **Step 7: Commit** — `feat(analytics): visitor_id, page_view, sự kiện chat phía server, backfill chat cũ`

---

### Task 2: UserAgentParser

**Files:**
- Create: `backend/Application/Services/UserAgentParser.cs`
- Test: `backend/Application.Tests/Services/UserAgentParserTests.cs`

**Interfaces:**
- Produces: `public static class UserAgentParser { public static (string Device, string Os, string Browser) Parse(string? userAgent); }`
  - Device ∈ `mobile | tablet | desktop`
  - Os ∈ `ios | android | windows | macos | linux | other`
  - Browser ∈ `zalo | facebook | instagram | edge | samsung | firefox | chrome | safari | other` — **in-app kiểm trước** (UA Zalo/Facebook chứa cả "Safari"/"Chrome").

- [ ] **Step 1: Viết test bảng** (`[Theory]` + `MemberData`), mỗi dòng (UA, device, os, browser):

| UA | kỳ vọng |
|---|---|
| `Mozilla/5.0 (iPhone; CPU iPhone OS 17_4 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.4 Mobile/15E148 Safari/604.1` | mobile, ios, safari |
| `Mozilla/5.0 (Linux; Android 14; SM-S918B) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Mobile Safari/537.36` | mobile, android, chrome |
| `… Android 13 … Chrome/120 Mobile Safari/537.36 Zalo android/12100503 ZaloTheme/light ZaloLanguage/vi` | mobile, android, zalo |
| `Mozilla/5.0 (iPhone; CPU iPhone OS 17_1 like Mac OS X) … Mobile/15E148 [FBAN/FBIOS;FBAV/450.0.0.38.108;…]` | mobile, ios, facebook |
| `… iPhone … Instagram 320.0.0.0 (iPhone14,2; iOS 17_1; vi_VN)` | mobile, ios, instagram |
| `Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36 Edg/124.0.0.0` | desktop, windows, edge |
| `Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36` | desktop, windows, chrome |
| `Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.4 Safari/605.1.15` | desktop, macos, safari |
| `Mozilla/5.0 (iPad; CPU OS 17_4 like Mac OS X) … Version/17.4 Mobile/15E148 Safari/604.1` | tablet, ios, safari |
| `Mozilla/5.0 (Linux; Android 13; SM-X710) … Chrome/124.0.0.0 Safari/537.36` (Android không có "Mobile") | tablet, android, chrome |
| `… Android 14 … SamsungBrowser/24.0 Chrome/117.0.0.0 Mobile Safari/537.36` | mobile, android, samsung |
| `Mozilla/5.0 (X11; Linux x86_64; rv:125.0) Gecko/20100101 Firefox/125.0` | desktop, linux, firefox |
| `""` và `null` | desktop, other, other |

- [ ] **Step 2: Chạy** — `dotnet test Application.Tests --filter UserAgentParserTests` ⇒ FAIL (chưa có lớp).
- [ ] **Step 3: Viết `Parse`** bằng `Contains` (OrdinalIgnoreCase) theo thứ tự ưu tiên trên; không regex nặng.
- [ ] **Step 4: Chạy lại** ⇒ PASS.
- [ ] **Step 5: Commit** — `feat(analytics): phân tích User-Agent (thiết bị, HĐH, trình duyệt, Zalo/Facebook trong app)`

---

### Task 3: EventsController nhận page_view + visitor id

**Files:**
- Modify: `backend/WebApi/Controllers/EventsController.cs`
- Test: `backend/WebApi.IntegrationTests/TrafficEventsTests.cs` (mới, `[Collection("api")]`)

**Interfaces:**
- Consumes: `AnalyticsEvent.TryCreate(..., visitorId)` (Task 1), `UserAgentParser.Parse` (Task 2).
- Produces: `EventBody(string? Name, string? SessionId, string? Lang, string? VisitorId, Dictionary<string,string?>? Props)`; server **ghi đè** `props["device"|"os"|"browser"]` từ UA (client không tự khai).

- [ ] **Step 1: Viết test**
  - `PageView_StoresVisitorPathAndParsedUa`: POST `/api/v1/events` body `{"name":"page_view","sessionId":"s","lang":"vi","visitorId":"v1","props":{"path":"/discover","screen":"390x844","os":"windows"}}` với header `User-Agent` = UA iPhone Safari ở Task 2 và `X-Country: VN` ⇒ 204; dòng trong DB có `VisitorId == "v1"`, props `path=/discover`, `screen=390x844`, `device=mobile`, `os=ios` (UA thắng giá trị client), `browser=safari`, `Country == "VN"`.
  - `ServerOnlyNames_Return400`: `chat_ask` và `chat_limit` ⇒ 400 `VALIDATION_ERROR`, không có dòng mới.
- [ ] **Step 2: Chạy** — `dotnet test WebApi.IntegrationTests --filter TrafficEventsTests` ⇒ FAIL.
- [ ] **Step 3: Sửa controller**: thêm `VisitorId` vào `EventBody`; thay dòng regex `device` bằng `var (device, os, browser) = UserAgentParser.Parse(ua);` gán 3 props; truyền `body?.VisitorId` vào `TryCreate`.
- [ ] **Step 4: Chạy lại** ⇒ PASS.
- [ ] **Step 5: Commit** — `feat(analytics): /events nhận page_view, visitor id, thiết bị/HĐH/trình duyệt từ UA`

---

### Task 4: Ghi sự kiện chat phía server

**Files:**
- Modify: `backend/Application/DTOs/Chat/ChatQuotaDto.cs` (`ChatTicket`)
- Modify: `backend/Infrastructure/Services/ChatQuotaService.cs`
- Modify: `backend/WebApi/Controllers/ChatController.cs:99-125` (`BeginChatAsync`)
- Test: `backend/WebApi.IntegrationTests/ChatLimitsTests.cs` (thêm test)

**Interfaces:**
- Consumes: `AnalyticsEvent.CreateServer` (Task 1).
- Produces:
  - `ChatTicket.TravelerId { get; set; }` (đổi từ get-only) và `ChatTicket.Tier : string` (`init`) ∈ `guest | member | premium`.
  - `chat_ask` ghi trong `RecordTokensAsync` (câu thành công; câu lỗi được hoàn ⇒ không ghi), props `tier`, `TravelerId = ticket.TravelerId` (null nếu `Guid.Empty`).
  - `chat_limit` ghi ngay trước mỗi `throw` sau ở `BeginAsync`, props `tier` + `code`: `GUEST_LIMIT_REACHED` (tier guest), `CHAT_DAILY_LIMIT_REACHED` (member/premium), `CHAT_IP_LIMIT_REACHED` (member), `CHAT_BUDGET_EXHAUSTED` (tier `guest` nếu chưa đăng ký, ngược lại `member` — lúc kiểm ngân sách chưa tính premium; báo cáo xếp code này vào khoá `budget` nên tier không ảnh hưởng). **Không** ghi cho `CHAT_EMAIL_UNVERIFIED` và `CHAT_LOGIN_REQUIRED`.
  - Ghi sự kiện bằng private `Task RecordEventAsync(string name, Guid? travelerId, string tier, string? code, CancellationToken ct)` trong `ChatQuotaService`: `_db.AnalyticsEvents.Add(...)` + `SaveChangesAsync`; bắt mọi exception ⇒ `LogWarning`, **không** làm hỏng chat.
- `ChatController.BeginChatAsync`: sau `var traveler = existing ?? CurrentTraveler;` thêm `if (ticket.TravelerId == Guid.Empty) ticket.TravelerId = traveler.Id;`

- [ ] **Step 1: Viết test** trong `ChatLimitsTests` (dùng `Host(...)` + `TestIpStartupFilter` có sẵn):
  - `ServerEvents_AskAndGuestLimit`: khách IP `203.0.113.91`, `CHAT_GUEST_DAILY_LIMIT=2`, hỏi 3 câu (client giữ cookie: dùng **cùng một** `HttpClient`) ⇒ DB có đúng 2 `chat_ask` tier `guest` cùng `TravelerId` khác null, và 1 `chat_limit` code `GUEST_LIMIT_REACHED`.
  - `ServerEvents_ProviderError_NoAsk`: provider ném lỗi (như `ProviderError_RefundsQuestion`) ⇒ không có `chat_ask` mới cho traveler đó.
  - `ServerEvents_MemberLimit`: tài khoản `CHAT_MEMBER_DAILY_LIMIT=1`, hỏi 2 câu ⇒ 1 `chat_ask` tier `member`, 1 `chat_limit` code `CHAT_DAILY_LIMIT_REACHED` tier `member`.
  Đếm theo `TravelerId`/thời điểm bắt đầu test để không lẫn dữ liệu test khác trong DB dùng chung.
- [ ] **Step 2: Chạy** — `dotnet test WebApi.IntegrationTests --filter "FullyQualifiedName~ChatLimitsTests"` ⇒ test mới FAIL.
- [ ] **Step 3: Sửa** `ChatTicket`, `ChatQuotaService` (gán `Tier` ở cả 2 nhánh tạo ticket), `ChatController`.
- [ ] **Step 4: Chạy lại** cả `ChatLimitsTests` + `ChatQuotaPerQuestionTests` + `TtsBudgetTests` ⇒ PASS.
- [ ] **Step 5: Commit** — `feat(analytics): ghi chat_ask / chat_limit phía server`

---

### Task 5: Giữ vĩnh viễn, gỡ liên kết khi xoá tài khoản, Insights chỉ đọc sự kiện phễu

**Files:**
- Modify: `backend/Infrastructure/Services/MaintenanceCleanupService.cs:77-80` + doc comment dòng 11 và 24
- Modify: `backend/Infrastructure/Services/AccountDataEraser.cs` (record `AccountErasureCounts` + `EraseAsync` + doc comment dòng 22)
- Modify: `backend/WebApi/Controllers/Admin/ReportsController.cs:163-164`
- Test: `backend/WebApi.IntegrationTests/AccountErasureTests.cs`, `ReportsAndSystemTests.cs`, test của `MaintenanceCleanupService` nếu có (`grep -rn MaintenanceCleanup backend/*Tests`)

**Interfaces:**
- Produces: `AccountErasureCounts` thêm trường `AnalyticsUnlinked` (int) =
  `UPDATE analytics_events SET traveler_id = NULL WHERE traveler_id IN (SELECT id FROM travelers WHERE linked_account_id = {id})`.
- Insights: chỉ lấy sự kiện có `Name` thuộc `{"guide_open","demo_question","login","unlock","chat_message","destination_open","checkin_attempt"}` (đặt hằng `FunnelNames` trong controller).

- [ ] **Step 1: Viết/sửa test**
  - Cleanup: sự kiện tạo 200 ngày trước **vẫn còn** sau `RunOnceAsync` (sửa test cũ nếu nó đang kỳ vọng xoá).
  - Erasure: tạo tài khoản + traveler + 1 `chat_ask` có `TravelerId` ⇒ sau xoá vĩnh viễn, dòng vẫn tồn tại, `TravelerId == null`, `counts.AnalyticsUnlinked == 1`.
  - Insights: seed 1 `page_view` + 1 `guide_open` trong khoảng ⇒ `audience.sessions` chỉ đếm phiên của `guide_open` (page_view không lọt vào).
- [ ] **Step 2: Chạy** ⇒ FAIL đúng các test trên.
- [ ] **Step 3: Sửa** 3 file; xoá đoạn xoá `AnalyticsEvents` và bỏ `{Events}` khỏi log; cập nhật comment "tự xoá sau 90 ngày" ⇒ "giữ vĩnh viễn (chủ dự án 14/11)".
- [ ] **Step 4: Chạy lại** ⇒ PASS.
- [ ] **Step 5: Commit** — `feat(analytics): giữ thống kê vĩnh viễn, xoá tài khoản thì gỡ liên kết, Insights bỏ page_view`

---

### Task 6: TrafficReportService + `GET /api/v1/admin/traffic`

**Files:**
- Create: `backend/Application/DTOs/Admin/TrafficDtos.cs`
- Create: `backend/Infrastructure/Services/TrafficReportService.cs` (đăng ký `AddScoped<TrafficReportService>()` ở `Program.cs` cạnh các service Infrastructure khác)
- Create: `backend/WebApi/Controllers/Admin/TrafficController.cs`
- Test: `backend/WebApi.IntegrationTests/TrafficReportTests.cs`

**Interfaces:**
- Consumes: sự kiện `page_view` (Task 3), `chat_ask` / `chat_limit` (Task 4), `PassportAccounts.CreatedAt`, `ChatDailyUsages` hàng `ChatDailyUsage.GlobalTravelerId`, config `CHAT_GLOBAL_DAILY_TOKENS` (mặc định 4000000).
- Produces (JSON camelCase, FE ở Task 8 dùng đúng tên):

```csharp
public sealed record TrafficQuery(string? Range, DateOnly? From, DateOnly? To, string? Device, string? Country, string? Path);
public sealed record TrafficPoint(DateTime At, IReadOnlyDictionary<string, int> Values);   // At = đầu bucket, giờ VN, Kind Unspecified
public sealed record TrafficSeries(IReadOnlyList<string> Keys, IReadOnlyList<TrafficPoint> Points);
public sealed record TrafficTotals(int Visitors, int PageViews, int ChatQuestions, int Chatters, int NewAccounts);
public sealed record TrafficKeyCount(string Key, int Count);
public sealed record TrafficTokenDay(DateOnly Date, long Tokens);
public sealed record TrafficResponse(
    DateTime From, DateTime To, string Bucket,                 // Bucket: "hour" | "day"; From/To giờ VN, To loại trừ
    TrafficTotals Totals, TrafficTotals Previous,              // Previous = khoảng cùng độ dài ngay trước
    TrafficSeries Visitors, TrafficSeries PageViews, TrafficSeries Pages, TrafficSeries NewVsReturning,
    TrafficSeries Devices, TrafficSeries Os, TrafficSeries Browsers, TrafficSeries Countries,
    TrafficSeries ChatByTier, TrafficSeries Chatters, TrafficSeries LimitHits, TrafficSeries NewAccounts,
    IReadOnlyList<TrafficTokenDay> TokensByDay, long DailyTokenBudget,
    IReadOnlyDictionary<string, IReadOnlyList<TrafficKeyCount>> Rankings);   // khoá: pages, countries, screens, browsers, os — top 10
```
- `TrafficReportService.GetAsync(TrafficQuery q, CancellationToken ct) : Task<TrafficResponse>`.
- `TrafficController`: `[Route("api/v1/admin/traffic")]`, `[Authorize(Policy = StaffPolicies.AnyStaff)]` (chỉ có 2 vai trò Admin/Manager — spec §2.1), kế thừa `StaffControllerBase`, `GET` nhận query `range, from, to, device, country, path`.

**Quy tắc (để test bám vào):**
- Khoảng: `range=24h` ⇒ 24 bucket giờ, kết thúc ở giờ hiện tại (giờ VN, gồm giờ đang chạy); `7d` / `30d` ⇒ N ngày VN gần nhất gồm hôm nay, bucket ngày; `from`/`to` ⇒ bucket ngày (một ngày ⇒ bucket giờ). Không tham số ⇒ `24h`. `to < from` hoặc > 366 ngày ⇒ 400 `VALIDATION_ERROR` (như `ResolveRange`).
- Mọi chuỗi có **đủ mọi bucket** (điền 0) và mọi điểm có **đủ mọi khoá** trong `Keys`.
- Visitors (Keys `["visitors"]`) = `COUNT(DISTINCT visitor_id)` của `page_view` (bỏ dòng visitor null); PageViews Keys `["views"]` = số `page_view`; Totals.Visitors đếm distinct trên cả khoảng (không cộng các bucket).
- Pages / Os / Browsers / Countries: `Keys` = 4 giá trị nhiều nhất trên **cả khoảng** + `"other"` nếu còn; thứ tự cố định theo tổng giảm dần (màu FE theo thứ tự này). Devices: `Keys` cố định `mobile, desktop, tablet`. Country null ⇒ `"unknown"`.
- NewVsReturning: visitor "new" trong bucket nếu `page_view` **đầu tiên mọi thời đại** của họ nằm trong bucket đó; còn lại "returning". Keys `new, returning`.
- Bộ lọc `device` / `country` / `path` áp cho mọi số liệu từ `page_view` (Visitors, PageViews, Pages, NewVsReturning, Devices, Os, Browsers, Countries, Rankings, Totals.Visitors/PageViews); **không** áp cho chat, tài khoản mới, token.
- ChatByTier: đếm `chat_ask`, Keys `guest, member, premium, unknown`. Chatters: `COUNT(DISTINCT traveler_id)` của `chat_ask`, Keys `["chatters"]`. Totals.ChatQuestions / Chatters trên cả khoảng.
- LimitHits: Keys `guest, member, premium, ip, budget`; khoá = `ip` nếu code `CHAT_IP_LIMIT_REACHED`, `budget` nếu `CHAT_BUDGET_EXHAUSTED`, ngược lại = tier. Mỗi ô = số người khác nhau `COUNT(DISTINCT COALESCE(traveler_id::text, id::text))`.
- NewAccounts: tài khoản chưa ẩn danh hoá (`AnonymizedAt == null`), như `ReportsController.Overview`; Keys `["accounts"]`.
- TokensByDay: mỗi ngày VN trong khoảng (với 24h: các ngày chạm khoảng), từ `ChatDailyUsages`.
- Gom **bằng SQL** (`Database.SqlQuery<T>` + tham số nội suy), không kéo sự kiện về RAM. Bucket giờ VN: kiểm kiểu cột `created_at` trước (`docker exec vitale_db psql -U postgres -d vitale_db -c "\d analytics_events"`) — `timestamp with time zone` ⇒ `date_trunc('hour', created_at AT TIME ZONE 'Asia/Ho_Chi_Minh')`; `without time zone` (giá trị UTC) ⇒ `date_trunc('hour', created_at + interval '7 hours')`. Thêm comment `// ponytail: gom trực tiếp trên analytics_events (index name+created_at); bảng tổng hợp theo giờ khi > vài triệu dòng/khoảng`.

- [ ] **Step 1: Viết test** (seed trực tiếp `AnalyticsEvent` qua `_factory.WithDbAsync`, dùng một khoảng ngày riêng trong quá khứ, vd. `from=2025-03-01&to=2025-03-02`, để không lẫn dữ liệu test khác):
  - `Visitors_DistinctPerBucketAndTotal`: visitor `a` có 3 page_view ngày 1, 1 ngày 2; `b` 1 ngày 2 ⇒ `visitors.points` = [1, 2], `totals.visitors == 2`, `totals.pageViews == 5`.
  - `VnDayBoundary`: page_view lúc `2025-03-01T17:30Z` ⇒ nằm ở bucket ngày `2025-03-02`.
  - `EmptyRange_ZeroFilled`: `from=2025-01-10&to=2025-01-16` không có dữ liệu ⇒ `bucket == "day"`, mỗi chuỗi 7 điểm, mọi giá trị 0, `totals` toàn 0.
  - `TopKeysPlusOther`: 6 path khác nhau ⇒ `pages.keys` = 4 path nhiều nhất + `"other"`, điểm cộng đúng.
  - `DeviceFilter_AppliesToTrafficNotChat`: lọc `device=mobile` ⇒ `pageViews` chỉ đếm mobile; `chatByTier` không đổi.
  - `NewVsReturning`: `a` lần đầu ngày 1 rồi quay lại ngày 2 ⇒ ngày 2 `{new:1 (b), returning:1 (a)}`.
  - `LimitHits_DistinctPeople`: cùng traveler 3 `chat_limit` code `GUEST_LIMIT_REACHED` cùng ngày + 1 `CHAT_BUDGET_EXHAUSTED` ⇒ ngày đó `{guest:1, budget:1}`.
  - `Range24h_Has24HourBuckets`: không tham số ⇒ `bucket == "hour"`, 24 điểm.
  - `Auth`: Admin 200, Manager 200, không đăng nhập 401 (dùng `StaffTestAuth.CreateClientAsync`).
  - `InvalidRange_400`: `from=2025-03-02&to=2025-03-01`.
- [ ] **Step 2: Chạy** — `dotnet test WebApi.IntegrationTests --filter TrafficReportTests` ⇒ FAIL.
- [ ] **Step 3: Viết DTO, service, controller** theo quy tắc trên.
- [ ] **Step 4: Chạy lại** ⇒ PASS; thêm `ReportsAndSystemTests` + `TrafficEventsTests` ⇒ PASS.
- [ ] **Step 5: Commit** — `feat(admin): API Traffic — lưu lượng, thiết bị, quốc gia, chat theo giờ/ngày VN`

---

### Task 7: Frontend thu thập page_view

**Files:**
- Modify: `frontend/src/lib/analytics.ts`
- Create: `frontend/src/components/site/PageViewTracker.tsx`
- Modify: `frontend/src/app/layout.tsx` (đặt `<PageViewTracker />` cạnh `<ClientErrorReporter />`)
- Test: `frontend/src/lib/__tests__/analytics.test.ts`, `frontend/src/components/site/__tests__/PageViewTracker.test.tsx`

**Interfaces:**
- Produces trong `analytics.ts`:
  - `AnalyticsName` thêm `'page_view'`.
  - `export function visitorId(): string | null` — localStorage khoá `vitale_vid`, tạo `crypto.randomUUID()` nếu chưa có; storage ném ⇒ `null`.
  - `export function normalizePath(pathname: string): string | null` — bỏ query/hash, bỏ tiền tố `/vi` hoặc `/en` (`/vi` ⇒ `/`), bỏ `/` cuối; `/admin…` ⇒ `null`; cắt 40 ký tự.
  - `track()` gửi thêm `visitorId` ở thân JSON (cạnh `sessionId`) cho mọi sự kiện.
  - `export function trackPageView(pathname: string): void` — `normalizePath` null ⇒ không gửi; ngược lại `track('page_view', { path, screen: \`${screen.width}x${screen.height}\` })`.
- `PageViewTracker`: client component, `usePathname()`; `useEffect` gọi `trackPageView(pathname)` mỗi khi `pathname` đổi; render `null`.

- [ ] **Step 1: Viết test**
  - `normalizePath`: `'/vi/discover'`→`'/discover'`, `'/en'`→`'/'`, `'/vi'`→`'/'`, `'/scan'`→`'/scan'`, `'/admin/traffic'`→`null`, `'/vi/dolls/'`→`'/dolls'`, chuỗi 60 ký tự → dài 40.
  - `trackPageView('/scan')` khi `location.hash = '#t=SECRET'` ⇒ thân beacon chứa `"path":"/scan"` và **không** chứa `SECRET`.
  - `visitorId()` ổn định giữa 2 lần gọi; khi `localStorage.getItem` ném ⇒ trả `null` và `trackPageView` vẫn gửi (thân có `"visitorId":null`).
  - `PageViewTracker`: mock `usePathname` lần lượt `/vi` rồi `/vi/discover` ⇒ 2 lần `sendBeacon`; `/admin/dashboard` ⇒ 0 lần.
- [ ] **Step 2: Chạy** — `cd frontend && npx jest src/lib/__tests__/analytics.test.ts src/components/site` ⇒ FAIL.
- [ ] **Step 3: Viết code** theo Interfaces.
- [ ] **Step 4: Chạy lại** ⇒ PASS; `npx tsc --noEmit` ⇒ 0 error.
- [ ] **Step 5: Commit** — `feat(analytics): gửi page_view khi đổi trang (mã khách ẩn danh, không gửi query/hash, bỏ qua admin)`

---

### Task 8: Trang `/admin/traffic`

**Files:**
- Create: `frontend/src/lib/adminTraffic.ts`
- Create: `frontend/src/components/admin/traffic/TrafficKpi.tsx`, `AreaTimeChart.tsx`, `StackedTimeChart.tsx`, `RankList.tsx`, `TrafficDashboard.tsx`
- Create: `frontend/src/app/admin/traffic/page.tsx`
- Modify: `frontend/src/components/admin/adminNav.ts` (mục `{ href: '/admin/traffic', label: 'Traffic', icon: 'Activity', roles: ['Admin', 'Manager'] }` ngay sau "Tổng quan"), `frontend/src/components/admin/AdminSidebar.tsx` (thêm `Activity` vào `ICONS`)
- Test: `frontend/src/components/admin/traffic/__tests__/TrafficDashboard.test.tsx`, `frontend/src/lib/__tests__/adminTraffic.test.ts`

**Interfaces:**
- Consumes: `GET /admin/traffic` — kiểu TS phản chiếu đúng `TrafficResponse` (Task 6) trong `adminTraffic.ts`; gọi qua `adminFetch` như `adminReports.ts`.
- Produces trong `adminTraffic.ts`:
  - `adminTrafficApi.get(params: { range?: '24h' | '7d' | '30d'; from?: string; to?: string; device?: string; country?: string; path?: string }): Promise<TrafficResponse>`
  - `export function toChartRows(s: TrafficSeries): Array<{ at: string } & Record<string, number>>` — làm phẳng cho recharts.
  - `export function deltaText(cur: number, prev: number): string` — `prev === 0` ⇒ `'—'`; ngược lại `↗ 18%` / `↘ 3%` / `0%` (làm tròn số nguyên).
  - `export const KEY_LABEL: Record<string, string>` — nhãn tiếng Việt: `mobile` Điện thoại, `desktop` Máy tính, `tablet` Máy tính bảng, `ios` iOS, `android` Android, `windows` Windows, `macos` macOS, `linux` Linux, `safari` Safari, `chrome` Chrome, `edge` Edge, `firefox` Firefox, `samsung` Samsung Internet, `zalo` Zalo (trong app), `facebook` Facebook (trong app), `instagram` Instagram (trong app), `guest` Khách, `member` Tài khoản thường, `premium` Premium, `unknown` Không rõ, `ip` Chặn theo mạng (IP), `budget` Hết ngân sách AI, `new` Người mới, `returning` Quay lại, `other` Khác, `visitors` Người dùng, `views` Lượt xem, `tokens` Token AI, `chatters` Người chat, `accounts` Tài khoản mới, `/` Nàng Tấm (trang chủ). Mã quốc gia hiển thị qua `Intl.DisplayNames(['vi'], { type: 'region' })`, `unknown` ⇒ Không rõ.
  - `export const SERIES_COLORS = ['#2a78d6', '#eb6834', '#1baf7a', '#eda100', '#e87ba4']` — thứ tự cố định theo vị trí khoá trong `Keys` (palette dataviz đã kiểm, 5 ô liền kề đạt CVD).
- Components:
  - `TrafficKpi({ label, value, previous, spark }: { label: string; value: string | number; previous: number | null; spark: number[] })` — số lớn + `deltaText` + sparkline area recharts (không trục).
  - `AreaTimeChart({ title, series, unit, bucket })` — 1 khoá ⇒ area tô nhạt + đường 2px; ≥ 2 khoá ⇒ nhiều đường, có chú thích kèm tổng.
  - `StackedTimeChart({ title, series, unit, bucket })` — `BarChart` cột chồng, khe 2px giữa đoạn, bo góc đoạn trên cùng, chú thích kèm tổng mỗi khoá.
  - Cả 2: trục X nhãn `HH:00` khi `bucket === 'hour'`, `dd/MM` khi `day`; tooltip hiện giờ/ngày + từng khoá + đơn vị; một trục y; lưới đứt nét nhạt.
  - `RankList({ title, rows })` — thanh ngang như `SplitList` ở `ManagerDashboard`.
  - `TrafficDashboard` — hàng chọn khoảng (24 giờ / 7 ngày / 30 ngày / Tuỳ chọn từ–đến) + 3 bộ lọc (thiết bị, quốc gia, trang — lựa chọn lấy từ `rankings` của lần tải trước); 5 KPI (Người dùng duy nhất, Lượt xem trang, Câu chat, TB câu / người chat = `chatQuestions / chatters` 1 chữ số thập phân hoặc `—`, Tài khoản mới); 4 nhóm biểu đồ theo spec §6 (Lưu lượng · Thiết bị & nơi truy cập · Chat với Nàng Tấm · Xếp hạng); token theo ngày: đổi `tokensByDay` thành `TrafficSeries` khoá `["tokens"]` và vẽ `StackedTimeChart` với `bucket="day"` (luôn theo ngày, kể cả khi đang xem 24 giờ), ngân sách ghi bằng chữ "Ngân sách: {dailyTokenBudget} / ngày" ở tiêu đề (không vẽ trục thứ hai); sparkline KPI lấy từ điểm của chuỗi tương ứng (TB câu = chatByTier tổng / chatters từng điểm, điểm chatters 0 ⇒ 0); tự tải lại mỗi 60 giây (`setInterval`, dọn khi unmount); lỗi API ⇒ `adminErrorText`.
- `page.tsx`: `'use client'`, render `<h1>Traffic</h1>` + `<TrafficDashboard />` (RoleGate đã bọc qua layout admin theo `rolesForPath`).

- [ ] **Step 1: Viết test**
  - `adminTraffic.test.ts`: `deltaText(118, 100) === '↗ 18%'`, `deltaText(97, 100) === '↘ 3%'`, `deltaText(5, 0) === '—'`; `toChartRows` giữ thứ tự điểm và điền khoá.
  - `TrafficDashboard.test.tsx` (mock `adminTrafficApi.get`, mock `recharts` `ResponsiveContainer` có kích thước cố định như các test admin hiện có): hiện 5 KPI với giá trị từ fixture; tiêu đề "Câu chat theo giờ" và chú thích "Khách" kèm tổng; bấm "7 ngày" ⇒ gọi lại với `range: '7d'`; fixture toàn 0 ⇒ KPI hiện `0` và `—`, không ném.
- [ ] **Step 2: Chạy** — `npx jest src/components/admin/traffic src/lib/__tests__/adminTraffic.test.ts` ⇒ FAIL.
- [ ] **Step 3: Viết code.**
- [ ] **Step 4: Chạy lại** ⇒ PASS; `npx tsc --noEmit` ⇒ 0; `npx eslint src/components/admin/traffic src/lib/adminTraffic.ts` ⇒ 0 error.
- [ ] **Step 5: Commit** — `feat(admin): trang Traffic — biểu đồ đường, cột chồng, xếp hạng kiểu Cloudflare`

---

### Task 9: Chính sách riêng tư, STATUS, kiểm chứng toàn bộ + soát giao diện thật

**Files:**
- Modify: `frontend/src/app/privacy/page.tsx` (mục "How long we keep data" / "Thời gian lưu" — thêm 1 câu mỗi ngôn ngữ; đổi `updated` thành `15/11/2026`)
- Modify: `STATUS.md` (mục mới trên cùng, theo mẫu các mục hiện có)

Câu thêm (giữ nguyên chữ):
- en: `To count visits, your browser keeps a random anonymous ID that is not linked to your name, email or IP address. Anonymous usage statistics (pages viewed, device type, country) are kept long-term; if your account is deleted they are no longer linked to you.`
- vi: `Để đếm lượt truy cập, trình duyệt của bạn giữ một mã ngẫu nhiên ẩn danh, không gắn với tên, email hay địa chỉ IP. Thống kê sử dụng ẩn danh (trang đã xem, loại thiết bị, quốc gia) được giữ lâu dài; nếu tài khoản bị xoá, số liệu này không còn liên kết với bạn.`

- [ ] **Step 1:** Sửa `/privacy`; chạy `npx jest src/app/privacy` (nếu có test) ⇒ PASS.
- [ ] **Step 2:** Áp migration DB dev: `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/migrate.ps1` ⇒ thành công; `docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT count(*) FROM analytics_events WHERE session_id='backfill'"` ⇒ bằng số câu hỏi `User` trong `chat_messages`.
- [ ] **Step 3:** `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1` ⇒ "dat cong kiem chung nen" (fail jest do timeout dưới tải ⇒ chạy riêng test đó 3 lần; chỉ coi là chập chờn khi cả 3 PASS, rồi chạy lại verify cho tới PASS sạch).
- [ ] **Step 4: Soát thật**: chạy app dev, mở vài trang công khai (`/vi`, `/vi/discover`, `/vi/dolls`) trên khung desktop và 390×844, đăng nhập `/admin` bằng tài khoản Admin dev, mở `/admin/traffic`, chụp màn hình 24 giờ / 7 ngày / 30 ngày; kiểm: số lượt xem tăng, thiết bị đúng, không nhãn chồng/tràn, tooltip hoạt động. Đăng nhập Manager ⇒ cũng thấy mục "Traffic".
- [ ] **Step 5: Commit** — `docs(privacy,status): thống kê ẩn danh giữ lâu dài; ghi STATUS trang Traffic`
- [ ] **Step 6:** `graphify update .` để sơ đồ code theo kịp.

---

## Ghi chú triển khai production (cho chủ dự án, không phải bước code)

Push ⇒ CI deploy backend (migration chạy lúc deploy, có backfill) và Cloudflare build frontend. Sau deploy: mở `vitale.com.vn` vài trang, rồi `/admin/traffic` ⇒ thấy lượt xem; kiểm cột quốc gia có giá trị (spec §11).
