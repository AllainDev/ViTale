using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

/// <summary>Tài khoản đã đăng ký (tạo thẳng trong DB + JWT thật) cho test chat — tránh rate limit /auth/login.</summary>
internal static class ChatTestAuth
{
    public static async Task<(HttpClient Client, Guid TravelerId)> RegisteredClientAsync(WebApplicationFactory<Program> host)
    {
        _ = host.CreateClient();
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();

        var email = $"itest-chat-{Guid.NewGuid():N}@example.com";
        var account = PassportAccount.CreateWithEmailPassword(email, auth.HashPassword("IntegrationTest123!"), "Chat Test");
        account.MarkEmailVerified();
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

/// <summary>V3-08 (E3): giới hạn chat theo tài khoản, ngân sách token, độ dài câu hỏi.</summary>
[Collection("api")]
public class ChatLimitsTests
{
    private readonly ViTaleApiFactory _factory;
    public ChatLimitsTests(ViTaleApiFactory factory) => _factory = factory;

    private WebApplicationFactory<Program> Host(IChatProvider provider, params (string Key, string Value)[] settings) =>
        _factory.WithWebHostBuilder(b =>
        {
            foreach (var (k, v) in settings) b.UseSetting(k, v);
            b.ConfigureTestServices(s => s.AddSingleton(provider));
        });

    private static Task<HttpResponseMessage> Ask(HttpClient c, string message = "Phở ở đâu ngon?") =>
        c.PostAsJsonAsync("/api/v1/chat/message", new { message, language = "vi" });

    private static async Task<JsonElement> Json(HttpResponseMessage res) => await res.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task NotLoggedIn_MessageAndStream_Return401_CHAT_LOGIN_REQUIRED()
    {
        using var host = Host(new FakeProvider());
        foreach (var path in new[] { "/api/v1/chat/message", "/api/v1/chat/stream" })
        {
            var res = await host.CreateClient().PostAsJsonAsync(path, new { message = "hi" });
            res.StatusCode.Should().Be(HttpStatusCode.Unauthorized, path);
            (await Json(res)).GetProperty("errorCode").GetString().Should().Be("CHAT_LOGIN_REQUIRED");
        }

        var quota = await Json(await host.CreateClient().GetAsync("/api/v1/chat/quota"));
        quota.GetProperty("mode").GetString().Should().Be("guest_demo");
        quota.GetProperty("limit").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task Member_FiveQuestionsPerDay_SixthIs403WithResetAt()
    {
        using var host = Host(new FakeProvider());
        var (client, _) = await ChatTestAuth.RegisteredClientAsync(host);

        for (var i = 0; i < 5; i++)
            (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.OK, $"câu {i + 1}");

        var quota = await Json(await client.GetAsync("/api/v1/chat/quota"));
        quota.GetProperty("mode").GetString().Should().Be("member_trial");
        quota.GetProperty("remaining").GetInt32().Should().Be(0);

        var sixth = await Ask(client);
        sixth.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var body = await Json(sixth);
        body.GetProperty("errorCode").GetString().Should().Be("CHAT_DAILY_LIMIT_REACHED");
        body.GetProperty("details").GetProperty("limit").GetInt32().Should().Be(5);
        body.GetProperty("details").GetProperty("resetAt").GetDateTime().Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public async Task ProviderError_RefundsQuestion()
    {
        using var host = Host(new FakeProvider { Fail = true });
        var (client, _) = await ChatTestAuth.RegisteredClientAsync(host);

        (await Ask(client)).IsSuccessStatusCode.Should().BeFalse();
        (await client.PostAsJsonAsync("/api/v1/chat/stream", new { message = "xin chào" })).Dispose();

        var quota = await Json(await client.GetAsync("/api/v1/chat/quota"));
        quota.GetProperty("remaining").GetInt32().Should().Be(5, "AI lỗi ⇒ lượt được hoàn (cả /message và /stream)");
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
    public async Task Owner_HasNoDailyLimit()
    {
        using var host = Host(new FakeProvider());
        var (client, _) = await ChatTestAuth.RegisteredClientAsync(host);
        var token = await SeedDollTokenAsync(host);
        (await client.PostAsJsonAsync("/api/v1/me/dolls/claim", new { token })).StatusCode.Should().Be(HttpStatusCode.OK);

        for (var i = 0; i < 7; i++)
            (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.OK, $"câu {i + 1}");
        (await Json(await client.GetAsync("/api/v1/chat/quota"))).GetProperty("mode").GetString().Should().Be("owner");
    }

    [Fact]
    public async Task UserTokenBudget_Exhausted_Returns503()
    {
        using var host = Host(new FakeProvider(), ("CHAT_USER_DAILY_TOKENS", "150"));
        var (client, _) = await ChatTestAuth.RegisteredClientAsync(host);

        (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.OK, "lượt đầu dùng 100 token < 150");
        (await Ask(client)).StatusCode.Should().Be(HttpStatusCode.OK, "trước lượt 2 mới dùng 100 token");
        var third = await Ask(client);
        third.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await Json(third)).GetProperty("errorCode").GetString().Should().Be("CHAT_BUDGET_EXHAUSTED");

        var quota = await Json(await client.GetAsync("/api/v1/chat/quota"));
        quota.GetProperty("remaining").GetInt32().Should().Be(3, "bị chặn vì ngân sách ⇒ không tiêu lượt");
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

    /// <summary>Provider giả: mỗi lượt 60+40 token; <see cref="Fail"/> ⇒ ném lỗi.</summary>
    internal sealed class FakeProvider : IChatProvider
    {
        public bool Fail { get; init; }
        public string Name => "fake";
        public int Priority => 0;
        public bool SupportsToolCalling => false;

        public Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest request, CancellationToken ct = default) =>
            Fail ? throw new InvalidOperationException("provider down")
                 : Task.FromResult(new ChatCompletionResult("Xin chào [SMILE]", Array.Empty<ToolCall>(), Name, 60, 40));

        public async IAsyncEnumerable<ChatStreamChunk> CompleteStreamAsync(
            ChatCompletionRequest request, [EnumeratorCancellation] CancellationToken ct = default)
        {
            await Task.Yield();
            yield return new ChatStreamChunk(ChatStreamKind.Content, "Xin chào");
            yield return new ChatStreamChunk(ChatStreamKind.Done, ProviderName: Name);
        }
    }
}
