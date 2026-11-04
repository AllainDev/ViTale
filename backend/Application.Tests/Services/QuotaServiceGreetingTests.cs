using Application.DTOs.Chat;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Services;
using Domain.Entities;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.Tests.Services;

/// <summary>
/// Lời chào upsell (Dương, Plan 3). Hợp nhất: chỉ gọi LLM khi tài khoản đã đăng nhập VÀ hết lượt —
/// khách / còn lượt nhận câu cố định (chống đốt token qua endpoint miễn phí).
/// </summary>
public class QuotaServiceGreetingTests
{
    private static Traveler Registered()
    {
        var t = Traveler.CreateAnonymous($"t-{Guid.NewGuid():N}");
        t.LinkAccount(Guid.NewGuid());
        return t;
    }

    private static readonly ChatQuotaDto Exhausted = new("member_trial", 5, 0, DateTime.UtcNow.AddHours(3), 5, false);

    private static (QuotaService Svc, IChatProvider Provider, Guid TravelerId) Build(
        Traveler traveler, ChatQuotaDto status, Func<ChatCompletionResult>? reply = null,
        Action<ChatCompletionRequest>? capture = null)
    {
        var chatQuota = Substitute.For<IChatQuotaService>();
        var travelers = Substitute.For<ITravelerRepository>();
        var provider = Substitute.For<IChatProvider>();
        travelers.GetByIdAsync(traveler.Id, Arg.Any<CancellationToken>()).Returns(traveler);
        chatQuota.GetStatusAsync(traveler, Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(status);
        provider.CompleteAsync(Arg.Do<ChatCompletionRequest>(r => capture?.Invoke(r)), Arg.Any<CancellationToken>())
                .Returns(_ => (reply ?? (() => new ChatCompletionResult("Greeting from mock.", new List<ToolCall>(), "test", 0, 0)))());
        return (new QuotaService(chatQuota, travelers, provider, NullLogger<QuotaService>.Instance), provider, traveler.Id);
    }

    private static Func<ChatCompletionResult> Reply(string text) =>
        () => new ChatCompletionResult(text, new List<ToolCall>(), "test", 0, 0);

    [Fact]
    public async Task Exhausted_CallsProviderOnce_ReturnsReply()
    {
        var (svc, provider, id) = Build(Registered(), Exhausted);

        var resp = await svc.GenerateGreetingAsync(id, "vi", CancellationToken.None);

        resp.Message.Should().Be("Greeting from mock.");
        await provider.Received(1).CompleteAsync(Arg.Any<ChatCompletionRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Guest_ReturnsFallback_WithoutCallingProvider()
    {
        var (svc, provider, id) = Build(Traveler.CreateAnonymous("guest"), new ChatQuotaDto("guest_demo", null, null, null));

        var resp = await svc.GenerateGreetingAsync(id, "vi", CancellationToken.None);

        resp.Message.Should().Be(QuotaService.GreetingFallbackVi);
        await provider.DidNotReceive().CompleteAsync(Arg.Any<ChatCompletionRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StillHasQuota_ReturnsFallback_WithoutCallingProvider()
    {
        var (svc, provider, id) = Build(Registered(), new ChatQuotaDto("member_trial", 5, 2, null, 3, false));

        await svc.GenerateGreetingAsync(id, "vi", CancellationToken.None);

        await provider.DidNotReceive().CompleteAsync(Arg.Any<ChatCompletionRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Unlimited_NoNumbers_ReturnsFallback_WithoutCallingProvider()
    {
        // CHAT_UNLIMITED_MEMBERS: Limit/Remaining null ⇒ không phải "hết lượt", không đốt token.
        var (svc, provider, id) = Build(Registered(), new ChatQuotaDto("member_trial", null, null, null, null, false));

        await svc.GenerateGreetingAsync(id, "vi", CancellationToken.None);

        await provider.DidNotReceive().CompleteAsync(Arg.Any<ChatCompletionRequest>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   \n  ")]
    public async Task LlmReturnsEmpty_FallsBackToDefaultVi(string reply)
    {
        var (svc, _, id) = Build(Registered(), Exhausted, Reply(reply));

        var resp = await svc.GenerateGreetingAsync(id, "vi", CancellationToken.None);

        resp.Message.Should().Contain("Mai mình lại kể chuyện nhé");
    }

    [Fact]
    public async Task LlmThrows_FallsBackToDefaultVi()
    {
        var (svc, _, id) = Build(Registered(), Exhausted, () => throw new InvalidOperationException("LLM down"));

        var resp = await svc.GenerateGreetingAsync(id, "vi", CancellationToken.None);

        resp.Message.Should().Contain("Mai mình lại kể chuyện nhé");
    }

    [Fact]
    public async Task LlmReplyIsTrimmed()
    {
        var (svc, _, id) = Build(Registered(), Exhausted, Reply("  \n  Chào bạn!  \n  "));

        (await svc.GenerateGreetingAsync(id, "vi", CancellationToken.None)).Message.Should().Be("Chào bạn!");
    }

    [Fact]
    public async Task SystemPromptContainsUsedAndLimit()
    {
        ChatCompletionRequest? captured = null;
        var (svc, _, id) = Build(Registered(), Exhausted, capture: r => captured = r);

        await svc.GenerateGreetingAsync(id, "vi", CancellationToken.None);

        captured.Should().NotBeNull();
        captured!.SystemPrompt.Should().Contain("5/5 câu");
        captured.SystemPrompt.Should().Contain("Nàng Tấm");
        captured.Messages.Should().HaveCount(1);
        captured.Messages[0].Role.Should().Be("user");
        captured.MaxTokens.Should().Be(100);
        captured.Temperature.Should().BeApproximately(0.7, 0.001);
    }
}
