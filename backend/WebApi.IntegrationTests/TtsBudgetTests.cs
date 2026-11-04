using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Interfaces.Services;
using Application.Services;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistence;
using Infrastructure.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace WebApi.IntegrationTests;

/// <summary>
/// V4-07 (F5–F8): giọng đọc chỉ cho tài khoản đã đăng ký; trần ký tự theo người + toàn hệ thống mỗi ngày (giờ VN),
/// đếm sau <c>SpeechText.ForSpeech</c>; vượt trần ⇒ 429 TTS_BUDGET_EXHAUSTED, không gọi nhà cung cấp.
/// </summary>
[Collection("api")]
public class TtsBudgetTests
{
    private readonly ViTaleApiFactory _factory;
    public TtsBudgetTests(ViTaleApiFactory factory) => _factory = factory;

    private sealed class FakeTts : ITextToSpeechService
    {
        public int Calls;
        public Task<byte[]> SynthesizeAsync(string text, string? language = null, CancellationToken ct = default)
        {
            Interlocked.Increment(ref Calls);
            return Task.FromResult(new byte[] { 1, 2, 3 });
        }
    }

    private WebApplicationFactory<Program> Host(FakeTts tts, params (string Key, string Value)[] settings) =>
        _factory.WithWebHostBuilder(b =>
        {
            foreach (var (k, v) in settings) b.UseSetting(k, v);
            b.ConfigureTestServices(s =>
            {
                s.RemoveAll<ITextToSpeechService>();
                s.AddSingleton<ITextToSpeechService>(tts);
            });
        });

    /// <summary>Văn bản đúng <paramref name="len"/> ký tự sau ForSpeech (kết thúc bằng dấu chấm ⇒ không bị thêm dấu).</summary>
    private static string Text(char c, int len) => new string(c, len - 1) + ".";

    private static Task<HttpResponseMessage> Speak(HttpClient c, string text) =>
        c.PostAsJsonAsync("/api/v1/chat/tts", new { text });

    private static async Task<JsonElement> Json(HttpResponseMessage res) => await res.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<int> TtsCharsAsync(WebApplicationFactory<Program> host, Guid travelerId)
    {
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var day = ChatQuotaService.VnToday(DateTime.UtcNow).Day;
        return await db.ChatDailyUsages.AsNoTracking()
            .Where(r => r.TravelerId == travelerId && r.Day == day)
            .Select(r => r.TtsChars)
            .FirstOrDefaultAsync();
    }

    [Fact]
    public async Task Guest_Returns401_TTS_LOGIN_REQUIRED_WithoutCallingProvider()
    {
        var tts = new FakeTts();
        using var host = Host(tts);

        var res = await Speak(host.CreateClient(), "Xin chào");

        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await Json(res)).GetProperty("errorCode").GetString().Should().Be("TTS_LOGIN_REQUIRED");
        tts.Calls.Should().Be(0);
    }

    [Fact]
    public async Task Registered_Returns200_AndCountsChars()
    {
        var tts = new FakeTts();
        using var host = Host(tts);
        var (client, id) = await ChatTestAuth.RegisteredClientAsync(host);

        var res = await Speak(client, "Xin chào");

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        res.Content.Headers.ContentType!.MediaType.Should().Be("audio/mpeg");
        tts.Calls.Should().Be(1);
        (await TtsCharsAsync(host, id)).Should().Be(SpeechText.ForSpeech("Xin chào").Length);
    }

    [Fact]
    public async Task UnlimitedMembers_IgnorePerUserCap_StillCountChars()
    {
        // Tạm thời không giới hạn lượt ⇒ giọng đọc không tắt giữa chừng vì trần ký tự theo người.
        var tts = new FakeTts();
        using var host = Host(tts, ("TTS_DAILY_CHARS_PER_USER", "100"), ("CHAT_UNLIMITED_MEMBERS", "true"));
        var (client, id) = await ChatTestAuth.RegisteredClientAsync(host);
        var text = Text('a', 60);

        (await Speak(client, text)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Speak(client, text)).StatusCode.Should().Be(HttpStatusCode.OK);
        tts.Calls.Should().Be(2);
        (await TtsCharsAsync(host, id)).Should().Be(120);
    }

    [Fact]
    public async Task PerUserCap_Exceeded_Returns429_ScopeUser()
    {
        var tts = new FakeTts();
        using var host = Host(tts, ("TTS_DAILY_CHARS_PER_USER", "100"), ("CHAT_UNLIMITED_MEMBERS", "false"));
        var (client, id) = await ChatTestAuth.RegisteredClientAsync(host);
        var text = Text('a', 60);

        (await Speak(client, text)).StatusCode.Should().Be(HttpStatusCode.OK);
        var second = await Speak(client, text);

        second.StatusCode.Should().Be((HttpStatusCode)429);
        var body = await Json(second);
        body.GetProperty("errorCode").GetString().Should().Be("TTS_BUDGET_EXHAUSTED");
        body.GetProperty("details").GetProperty("scope").GetString().Should().Be("user");
        body.GetProperty("details").GetProperty("resetAt").GetDateTime().Should().BeAfter(DateTime.UtcNow);
        tts.Calls.Should().Be(1);
        (await TtsCharsAsync(host, id)).Should().Be(60);
    }

    [Fact]
    public async Task GlobalCap_Exceeded_Returns429_ScopeGlobal_AndUserCharsNotIncreased()
    {
        var tts = new FakeTts();
        using var host = Host(tts, ("TTS_GLOBAL_DAILY_CHARS", "100"));
        var (client, id) = await ChatTestAuth.RegisteredClientAsync(host);
        // Hàng tổng dùng chung với các test khác trong cùng ngày ⇒ đặt về 0 trước.
        var day = ChatQuotaService.VnToday(DateTime.UtcNow).Day;
        await _factory.WithDbAsync(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE chat_daily_usage SET tts_chars = 0 WHERE traveler_id = {ChatDailyUsage.GlobalTravelerId} AND day = {day}"));
        var text = Text('b', 60);

        (await Speak(client, text)).StatusCode.Should().Be(HttpStatusCode.OK);
        var second = await Speak(client, text);

        second.StatusCode.Should().Be((HttpStatusCode)429);
        var body = await Json(second);
        body.GetProperty("errorCode").GetString().Should().Be("TTS_BUDGET_EXHAUSTED");
        body.GetProperty("details").GetProperty("scope").GetString().Should().Be("global");
        tts.Calls.Should().Be(1);
        (await TtsCharsAsync(host, id)).Should().Be(60);
    }

    [Fact]
    public async Task ConcurrentRequests_NeverExceedCap()
    {
        var tts = new FakeTts();
        using var host = Host(tts, ("TTS_DAILY_CHARS_PER_USER", "100"), ("CHAT_UNLIMITED_MEMBERS", "false"));
        var (client, id) = await ChatTestAuth.RegisteredClientAsync(host);
        var text = Text('c', 20);

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Speak(client, text)));

        results.Select(r => (int)r.StatusCode).Should().BeEquivalentTo(new[] { 200, 200, 200, 200, 200, 429, 429, 429, 429, 429 });
        results.Count(r => r.StatusCode == (HttpStatusCode)429).Should().Be(5);
        tts.Calls.Should().Be(5);
        (await TtsCharsAsync(host, id)).Should().Be(100);
    }

    [Fact]
    public async Task OnlyActionTags_Returns204_AndCountsNothing()
    {
        var tts = new FakeTts();
        using var host = Host(tts);
        var (client, id) = await ChatTestAuth.RegisteredClientAsync(host);

        var res = await Speak(client, "[SMILE]");

        res.StatusCode.Should().Be(HttpStatusCode.NoContent);
        tts.Calls.Should().Be(0);
        (await TtsCharsAsync(host, id)).Should().Be(0);
    }
}
