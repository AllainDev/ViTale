using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

/// <summary>Tài khoản đã đăng ký (tạo thẳng trong DB + JWT thật) cho test chat — tránh rate limit /auth/login.</summary>
internal static class ChatTestAuth
{
    public static async Task<(HttpClient Client, Guid TravelerId)> RegisteredClientAsync(WebApplicationFactory<Program> host, bool emailVerified = true)
    {
        _ = host.CreateClient();
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();

        var email = $"itest-chat-{Guid.NewGuid():N}@example.com";
        var account = PassportAccount.CreateWithEmailPassword(email, auth.HashPassword("IntegrationTest123!"), "Chat Test");
        if (emailVerified) account.MarkEmailVerified();
        db.PassportAccounts.Add(account);
        var traveler = Traveler.CreateAnonymous($"itest-{Guid.NewGuid():N}");
        traveler.LinkAccount(account.Id);
        db.Travelers.Add(traveler);
        await db.SaveChangesAsync();

        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", auth.GenerateJwt(traveler.Id, email, true));
        return (client, traveler.Id);
    }
}

/// <summary>
/// Giới hạn chat hợp nhất (V3-08 + freemium Dương): khách không gọi AI; tài khoản thường 5 lượt / 24 h quy ra token;
/// Premium hoặc đã quét QR ⇒ 50; phải xác minh email; tối đa N tài khoản thường / IP; ngân sách hệ thống.
/// </summary>
[Collection("api")]
public class ChatLimitsTests
{
    private readonly ViTaleApiFactory _factory;
    public ChatLimitsTests(ViTaleApiFactory factory) => _factory = factory;

    /// <summary>1 lượt = 100 token = đúng 1 câu của <see cref="FakeProvider"/> mặc định (60 + 40).</summary>
    private WebApplicationFactory<Program> Host(IChatProvider provider, params (string Key, string Value)[] settings) =>
        _factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("CHAT_TOKENS_PER_QUESTION", "100");
            // Ghim hạn mức để các test cơ chế không phụ thuộc mặc định sản phẩm (khách 10 / thường 50 / Premium 100).
            b.UseSetting("CHAT_MEMBER_DAILY_LIMIT", "5");
            b.UseSetting("CHAT_PREMIUM_DAILY_LIMIT", "50");
            // Ghim CHAT_UNLIMITED_MEMBERS=false (giống mặc định) để test hạn mức không phụ thuộc env máy chạy.
            b.UseSetting("CHAT_UNLIMITED_MEMBERS", "false");
            foreach (var (k, v) in settings) b.UseSetting(k, v);
            b.ConfigureTestServices(s =>
            {
                s.AddSingleton(provider);
                s.AddSingleton<IStartupFilter, TestIpStartupFilter>();
            });
        });

    private static Task<HttpResponseMessage> Ask(HttpClient c, string message = "Phở ở đâu ngon?") =>
        c.PostAsJsonAsync("/api/v1/chat/message", new { message, language = "vi" });

    private static async Task<JsonElement> Json(HttpResponseMessage res) => await res.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<string?> Code(HttpResponseMessage res) => (await Json(res)).GetProperty("errorCode").GetString();

    private static async Task<int> Remaining(HttpClient c) =>
        (await Json(await c.GetAsync("/api/v1/chat/quota"))).GetProperty("remaining").GetInt32();

    [Fact]
    public async Task Guest_TenQuestionsPerIp_EleventhIs403_GUEST_LIMIT_REACHED()
    {
        // Không ghim CHAT_GUEST_DAILY_LIMIT ⇒ kiểm luôn mặc định sản phẩm (chủ dự án 14/11: khách 10 câu).
        using var host = Host(new FakeProvider());
        HttpClient Guest()
        {
            // Mỗi client không giữ cookie ⇒ khách mới tinh — lượt vẫn phải tính theo IP.
            var c = host.CreateClient();
            c.DefaultRequestHeaders.Add(TestIpStartupFilter.Header, "203.0.113.77");
            return c;
        }

        var before = await Json(await Guest().GetAsync("/api/v1/chat/quota"));
        before.GetProperty("mode").GetString().Should().Be("guest_demo");
        before.GetProperty("limit").GetInt32().Should().Be(10);
        before.GetProperty("remaining").GetInt32().Should().Be(10);

        for (var i = 0; i < 10; i++)
            (await Ask(Guest())).StatusCode.Should().Be(HttpStatusCode.OK, $"câu {i + 1}");
        (await Remaining(Guest())).Should().Be(0);

        var eleventh = await Guest().PostAsJsonAsync("/api/v1/chat/stream", new { message = "hi" });
        eleventh.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var body = await Json(eleventh);
        body.GetProperty("errorCode").GetString().Should().Be("GUEST_LIMIT_REACHED");
        body.GetProperty("details").GetProperty("limit").GetInt32().Should().Be(10);
    }

    [Fact]
    public async Task AccessoryTaps_AreFree_ForGuestsAndMembers()
    {
        // Chạm nón/áo đọc thẳng KB (không gọi AI) ⇒ không tính lượt, khách cũng dùng được.
        using var host = Host(new FakeProvider());
        _ = host.CreateClient();
        using (var scope = host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
            db.HanoiKnowledges.Add(HanoiKnowledge.Create("culture", "Nón ba tầm Bắc Bộ three-tier conical hat",
                "Nón ba tầm là gì?", "Nón.", "vi"));
            await db.SaveChangesAsync();
        }

        for (var i = 0; i < 4; i++)
        {
            var tap = await host.CreateClient().GetAsync("/api/v1/chat/accessory/nonBaTam?language=vi");
            tap.StatusCode.Should().Be(HttpStatusCode.OK, $"khách chạm {i + 1}");
            (await tap.Content.ReadAsStringAsync()).Should().Contain("event: done");
        }

        var (member, _) = await ChatTestAuth.RegisteredClientAsync(host);
        (await member.GetAsync("/api/v1/chat/accessory/nonBaTam?language=vi")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Remaining(member)).Should().Be(5);
    }

    [Fact]
    public async Task ShortAnswers_StillCostOneUnitEach()
    {
        // FakeProvider mặc định tốn rất ít token — trước đây phần dư được trả lại ⇒ hỏi vượt 5 câu.
        using var host = Host(new FakeProvider { PromptTokens = 5, CompletionTokens = 5 });
        var (client, _) = await ChatTestAuth.RegisteredClientAsync(host);

        for (var i = 0; i < 5; i++)
            (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.OK, $"câu {i + 1}");
        (await Remaining(client)).Should().Be(0);
        (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteSession_OnlyOwner_RemovesSessionAndMessages()
    {
        using var host = Host(new FakeProvider());
        var (owner, _) = await ChatTestAuth.RegisteredClientAsync(host);
        var (other, _) = await ChatTestAuth.RegisteredClientAsync(host);
        var sid = (await Json(await Ask(owner))).GetProperty("sessionId").GetString();

        (await other.DeleteAsync($"/api/v1/chat/sessions/{sid}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await owner.GetAsync($"/api/v1/chat/sessions/{sid}/messages")).StatusCode.Should().Be(HttpStatusCode.OK);

        (await owner.DeleteAsync($"/api/v1/chat/sessions/{sid}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await owner.GetAsync($"/api/v1/chat/sessions/{sid}/messages")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Member_FiveUnits_SixthIs403WithResetAt()
    {
        using var host = Host(new FakeProvider());
        var (client, _) = await ChatTestAuth.RegisteredClientAsync(host);

        for (var i = 0; i < 5; i++)
            (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.OK, $"câu {i + 1}");

        var quota = await Json(await client.GetAsync("/api/v1/chat/quota"));
        quota.GetProperty("mode").GetString().Should().Be("member_trial");
        quota.GetProperty("remaining").GetInt32().Should().Be(0);
        quota.GetProperty("used").GetInt32().Should().Be(5);
        quota.GetProperty("premiumLimit").GetInt32().Should().Be(50, "màn hết lượt hứa đúng số câu búp bê mở (FINDINGS V4-004)");

        var sixth = await Ask(client);
        sixth.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var body = await Json(sixth);
        body.GetProperty("errorCode").GetString().Should().Be("CHAT_DAILY_LIMIT_REACHED");
        body.GetProperty("details").GetProperty("limit").GetInt32().Should().Be(5);
        body.GetProperty("details").GetProperty("resetAt").GetDateTime().Should().BeAfter(DateTime.UtcNow.AddHours(23));
    }

    [Fact]
    public async Task LongAnswers_StillCostOneUnitEach()
    {
        // V4-04 (F11): 250 token / câu (gấp 2,5 mức giữ chỗ) vẫn chỉ trừ 1 lượt ⇒ hỏi đủ 3 câu, câu 4 bị chặn.
        using var host = Host(new FakeProvider { PromptTokens = 150, CompletionTokens = 100 }, ("CHAT_MEMBER_DAILY_LIMIT", "3"));
        var (client, _) = await ChatTestAuth.RegisteredClientAsync(host);

        (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Remaining(client)).Should().Be(2);
        (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.OK);
        var fourth = await Ask(client);
        fourth.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Code(fourth)).Should().Be("CHAT_DAILY_LIMIT_REACHED");
    }

    [Fact]
    public async Task ParallelRequests_CannotExceedLimit()
    {
        using var host = Host(new FakeProvider());
        var (client, _) = await ChatTestAuth.RegisteredClientAsync(host);

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Ask(client)));

        results.Count(r => r.StatusCode == HttpStatusCode.OK).Should().Be(5);
    }

    [Fact]
    public async Task ProviderError_RefundsQuestion()
    {
        using var host = Host(new FakeProvider { Fail = true });
        var (client, _) = await ChatTestAuth.RegisteredClientAsync(host);

        (await Ask(client)).IsSuccessStatusCode.Should().BeFalse();

        (await Remaining(client)).Should().Be(5, "AI lỗi ⇒ lượt được hoàn");
    }

    [Fact]
    public async Task MessageTooLong_Returns400()
    {
        using var host = Host(new FakeProvider());
        var (client, _) = await ChatTestAuth.RegisteredClientAsync(host);

        var res = await Ask(client, new string('a', 501));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await Json(res);
        body.GetProperty("errorCode").GetString().Should().Be("CHAT_MESSAGE_TOO_LONG");
        body.GetProperty("details").GetProperty("max").GetInt32().Should().Be(500);

        (await Ask(client, new string('a', 500))).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UnverifiedEmail_Returns403()
    {
        using var host = Host(new FakeProvider());
        var (client, _) = await ChatTestAuth.RegisteredClientAsync(host, emailVerified: false);

        var res = await Ask(client);
        res.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Code(res)).Should().Be("CHAT_EMAIL_UNVERIFIED");
    }

    [Fact]
    public async Task DollOwner_IsPremium_FiftyUnits()
    {
        using var host = Host(new FakeProvider());
        var (client, _) = await ChatTestAuth.RegisteredClientAsync(host);
        var token = await SeedDollTokenAsync(host);
        (await client.PostAsJsonAsync("/api/v1/me/dolls/claim", new { token })).StatusCode.Should().Be(HttpStatusCode.OK);

        for (var i = 0; i < 7; i++)
            (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.OK, $"câu {i + 1}");
        var quota = await Json(await client.GetAsync("/api/v1/chat/quota"));
        quota.GetProperty("mode").GetString().Should().Be("premium");
        quota.GetProperty("limit").GetInt32().Should().Be(50);
        quota.GetProperty("remaining").GetInt32().Should().Be(43);
    }

    [Fact]
    public async Task PremiumSubscription_IsPremium()
    {
        using var host = Host(new FakeProvider());
        var (client, travelerId) = await ChatTestAuth.RegisteredClientAsync(host);
        using (var scope = host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
            var sub = PremiumSubscription.CreateMonthly(travelerId, DateTime.UtcNow, null, createdByAdmin: true);
            sub.Activate(DateTime.UtcNow, null);
            db.PremiumSubscriptions.Add(sub);
            await db.SaveChangesAsync();
        }

        var quota = await Json(await client.GetAsync("/api/v1/chat/quota"));
        quota.GetProperty("mode").GetString().Should().Be("premium");
        quota.GetProperty("isPremium").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task ManyFreeAccountsSameIp_FourthIs429()
    {
        using var host = Host(new FakeProvider());
        var ip = $"10.{Random.Shared.Next(255)}.{Random.Shared.Next(255)}.{Random.Shared.Next(1, 255)}";
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
        {
            var (client, _) = await ChatTestAuth.RegisteredClientAsync(host);
            client.DefaultRequestHeaders.Add(TestIpStartupFilter.Header, ip);
            var res = await Ask(client);
            statuses.Add(res.StatusCode);
            if (i == 3) (await Code(res)).Should().Be("CHAT_IP_LIMIT_REACHED");
        }
        statuses.Should().Equal(HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task UnlimitedMembers_NoQuestionLimit_NoIpLimit_QuotaHasNoNumbers()
    {
        // Tạm thời (05/11): đã đăng nhập thì hỏi không giới hạn; nhiều tài khoản chung wifi (buổi demo) không bị 429.
        using var host = Host(new FakeProvider(), ("CHAT_UNLIMITED_MEMBERS", "true"), ("CHAT_MEMBER_DAILY_LIMIT", "2"));
        var ip = $"10.{Random.Shared.Next(255)}.{Random.Shared.Next(255)}.{Random.Shared.Next(1, 255)}";
        for (var a = 0; a < 4; a++)
        {
            var (client, _) = await ChatTestAuth.RegisteredClientAsync(host);
            client.DefaultRequestHeaders.Add(TestIpStartupFilter.Header, ip);
            for (var i = 0; i < 3; i++)
                (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.OK, $"tài khoản {a + 1}, câu {i + 1}");
            if (a > 0) continue;
            var quota = await Json(await client.GetAsync("/api/v1/chat/quota"));
            quota.GetProperty("mode").GetString().Should().Be("member_trial");
            quota.GetProperty("limit").ValueKind.Should().Be(JsonValueKind.Null, "FE không hiện \"còn N lượt\", không khoá");
            quota.GetProperty("remaining").ValueKind.Should().Be(JsonValueKind.Null);
        }
    }

    [Fact]
    public async Task GlobalTokenBudget_Exhausted_Returns503_WithoutSpendingUnits()
    {
        using var host = Host(new FakeProvider(), ("CHAT_GLOBAL_DAILY_TOKENS", "1"));
        var (client, _) = await ChatTestAuth.RegisteredClientAsync(host);

        await Ask(client); // câu này có thể OK hoặc 503 tuỳ test khác — sau nó ngân sách hôm nay chắc chắn ≥ 1
        var before = await Remaining(client);
        var res = await Ask(client);
        res.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await Code(res)).Should().Be("CHAT_BUDGET_EXHAUSTED");
        (await Remaining(client)).Should().Be(before);
    }

    private static async Task<List<AnalyticsEvent>> ServerEvents(WebApplicationFactory<Program> host, DateTime since)
    {
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
        return await db.AnalyticsEvents.AsNoTracking()
            .Where(e => (e.Name == "chat_ask" || e.Name == "chat_limit") && e.CreatedAt >= since).ToListAsync();
    }

    [Fact]
    public async Task ServerEvents_AskAndGuestLimit()
    {
        var since = DateTime.UtcNow;
        using var host = Host(new FakeProvider(), ("CHAT_GUEST_DAILY_LIMIT", "2"));
        var client = host.CreateClient(); // cùng client ⇒ giữ cookie khách
        client.DefaultRequestHeaders.Add(TestIpStartupFilter.Header, "203.0.113.91");
        for (var i = 0; i < 2; i++) (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var ev = await ServerEvents(host, since);
        var guestId = ev.Where(e => e.Name == "chat_ask" && e.ReadProps().GetValueOrDefault("tier") == "guest")
            .Select(e => e.TravelerId).FirstOrDefault();
        guestId.Should().NotBeNull();
        var mine = ev.Where(e => e.TravelerId == guestId).ToList();
        var asks = mine.Where(e => e.Name == "chat_ask").ToList();
        asks.Should().HaveCount(2);
        asks.Should().OnlyContain(e => e.ReadProps()["tier"] == "guest");
        var limits = mine.Where(e => e.Name == "chat_limit").ToList();
        limits.Should().HaveCount(1);
        limits[0].ReadProps().Should().Contain("code", "GUEST_LIMIT_REACHED").And.Contain("tier", "guest");
    }

    [Fact]
    public async Task ServerEvents_ProviderError_NoAsk()
    {
        var since = DateTime.UtcNow;
        using var host = Host(new FakeProvider { Fail = true });
        var (client, travelerId) = await ChatTestAuth.RegisteredClientAsync(host);
        (await Ask(client)).IsSuccessStatusCode.Should().BeFalse();

        (await ServerEvents(host, since)).Should().NotContain(e => e.Name == "chat_ask" && e.TravelerId == travelerId);
    }

    [Fact]
    public async Task ServerEvents_MemberLimit()
    {
        var since = DateTime.UtcNow;
        using var host = Host(new FakeProvider(), ("CHAT_MEMBER_DAILY_LIMIT", "1"));
        var (client, travelerId) = await ChatTestAuth.RegisteredClientAsync(host);
        (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var mine = (await ServerEvents(host, since)).Where(e => e.TravelerId == travelerId).ToList();
        mine.Should().ContainSingle(e => e.Name == "chat_ask").Which.ReadProps().Should().Contain("tier", "member");
        mine.Should().ContainSingle(e => e.Name == "chat_limit").Which.ReadProps()
            .Should().Contain("code", "CHAT_DAILY_LIMIT_REACHED").And.Contain("tier", "member");
    }

    private static async Task<string> SeedDollTokenAsync(WebApplicationFactory<Program> host)
    {
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
        var model = Character.CreateEmpty($"Chat {Guid.NewGuid():N}"[..20], null, null, "");
        model.AttachFile("https://r2.example/models/chat-test.glb", "models/chat-test.glb", 2048, DateTime.UtcNow);
        db.Characters.Add(model);
        var doll = Product.Create($"Doll {Guid.NewGuid():N}"[..20], "Huế", ProductType.Doll);
        doll.SetModel(model.Id);
        db.Products.Add(doll);
        await db.SaveChangesAsync();
        var tokens = await scope.ServiceProvider.GetRequiredService<ITokenService>().GenerateTokensAsync(doll.Id, 1, "itest", null);
        return tokens[0].Token;
    }

    /// <summary>Chỉ trong test: đặt IP client từ header (TestServer không có IP thật ⇒ mặc định bỏ qua giới hạn IP).</summary>
    private sealed class TestIpStartupFilter : IStartupFilter
    {
        public const string Header = "X-Test-Client-Ip";

        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (ctx, nextMw) =>
            {
                if (ctx.Request.Headers.TryGetValue(Header, out var ip)) ctx.Connection.RemoteIpAddress = IPAddress.Parse(ip!);
                await nextMw();
            });
            next(app);
        };
    }

    /// <summary>Provider giả: mỗi câu PromptTokens + CompletionTokens (mặc định 60 + 40); <see cref="Fail"/> ⇒ ném lỗi.</summary>
    internal sealed class FakeProvider : IChatProvider
    {
        public bool Fail { get; init; }
        public int PromptTokens { get; init; } = 60;
        public int CompletionTokens { get; init; } = 40;
        public string Name => "fake";
        public int Priority => 0;
        public bool SupportsToolCalling => false;

        public Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest request, CancellationToken ct = default) =>
            Fail ? throw new InvalidOperationException("provider down")
                 : Task.FromResult(new ChatCompletionResult("Xin chào [SMILE]", Array.Empty<ToolCall>(), Name, PromptTokens, CompletionTokens));

        public async IAsyncEnumerable<ChatStreamChunk> CompleteStreamAsync(
            ChatCompletionRequest request, [EnumeratorCancellation] CancellationToken ct = default)
        {
            await Task.Yield();
            yield return new ChatStreamChunk(ChatStreamKind.Content, "Xin chào");
            yield return new ChatStreamChunk(ChatStreamKind.Done, ProviderName: Name);
        }
    }
}

