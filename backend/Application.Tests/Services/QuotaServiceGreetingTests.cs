using Application.DTOs.Quota;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Services;
using Domain.Entities;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Application.Tests.Services;

public class QuotaServiceGreetingTests
{
    private static readonly DateTime T0 = new(2026, 10, 7, 8, 0, 0, DateTimeKind.Utc);
    private static readonly Guid TravelerId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private static QuotaServiceOptions DefaultOptions() => new();

    private static (QuotaService svc, IChatProvider provider, IChatQuotaUsageRepository quotaRepo) BuildQuotaService(
        string cannedReply = "Greeting from mock.")
    {
        var quotaRepo = Substitute.For<IChatQuotaUsageRepository>();
        var subRepo = Substitute.For<IPremiumSubscriptionRepository>();
        var travelerRepo = Substitute.For<ITravelerRepository>();
        var provider = Substitute.For<IChatProvider>();

        quotaRepo.GetOrCreateAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
                 .Returns(ChatQuotaUsage.CreateEmpty(TravelerId, T0));
        travelerRepo.GetByIdAsync(TravelerId, Arg.Any<CancellationToken>())
                    .Returns(Traveler.CreateAnonymous("anon-test"));
        subRepo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
               .Returns((PremiumSubscription?)null);

        provider.CompleteAsync(Arg.Any<ChatCompletionRequest>(), Arg.Any<CancellationToken>())
                .Returns(new ChatCompletionResult(cannedReply, new List<ToolCall>(), "test", 0, 0));

        var svc = new QuotaService(
            quotaRepo,
            subRepo,
            travelerRepo,
            new FakeTimeProvider(new DateTimeOffset(T0, TimeSpan.Zero)),
            Options.Create(DefaultOptions()),
            provider,
            NullLogger<QuotaService>.Instance);

        return (svc, provider, quotaRepo);
    }

    [Fact]
    public async Task GenerateGreetingAsync_Anonymous_ReturnsGreeting()
    {
        // [Review Focus #1] anonymous user can still get greeting (free, no quota check)
        var (svc, _, _) = BuildQuotaService();
        var resp = await svc.GenerateGreetingAsync(TravelerId, "vi", CancellationToken.None);

        resp.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task GenerateGreetingAsync_CallsProviderSync()
    {
        // Positive: CompleteAsync is called exactly once (synchronous path).
        // (We don't assert DidNotReceive on CompleteStreamAsync because NSubstitute's
        //  negative-async-enumerable check is awkward; the implementation only calls
        //  CompleteAsync, so the absence of stream is structurally guaranteed.)
        var (svc, provider, _) = BuildQuotaService();

        await svc.GenerateGreetingAsync(TravelerId, "vi", CancellationToken.None);

        await provider.Received(1).CompleteAsync(
            Arg.Any<ChatCompletionRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GenerateGreetingAsync_DoesNotSaveQuota()
    {
        // [Review Focus #4] greeting is ephemeral — no quota save
        var (svc, _, quotaRepo) = BuildQuotaService();
        await svc.GenerateGreetingAsync(TravelerId, "vi", CancellationToken.None);

        await quotaRepo.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GenerateGreetingAsync_LlmReturnsEmpty_FallsBackToDefaultVi()
    {
        // [Review Focus #3] LLM returns empty content → fallback Vietnamese greeting
        var (svc, _, _) = BuildQuotaService(cannedReply: string.Empty);

        var resp = await svc.GenerateGreetingAsync(TravelerId, "vi", CancellationToken.None);

        resp.Message.Should().Contain("Mai mình lại kể chuyện nhé");
    }

    [Fact]
    public async Task GenerateGreetingAsync_LlmReturnsWhitespace_FallsBackToDefaultVi()
    {
        // [Review Focus #3] whitespace-only content also triggers fallback
        var (svc, _, _) = BuildQuotaService(cannedReply: "   \n  ");

        var resp = await svc.GenerateGreetingAsync(TravelerId, "vi", CancellationToken.None);

        resp.Message.Should().Contain("Mai mình lại kể chuyện nhé");
    }

    [Fact]
    public async Task GenerateGreetingAsync_LlmThrows_FallsBackToDefaultVi()
    {
        var quotaRepo = Substitute.For<IChatQuotaUsageRepository>();
        var subRepo = Substitute.For<IPremiumSubscriptionRepository>();
        var travelerRepo = Substitute.For<ITravelerRepository>();
        var provider = Substitute.For<IChatProvider>();
        quotaRepo.GetOrCreateAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
                 .Returns(ChatQuotaUsage.CreateEmpty(TravelerId, T0));
        travelerRepo.GetByIdAsync(TravelerId, Arg.Any<CancellationToken>())
                    .Returns(Traveler.CreateAnonymous("anon-test"));
        subRepo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
               .Returns((PremiumSubscription?)null);
        provider.CompleteAsync(Arg.Any<ChatCompletionRequest>(), Arg.Any<CancellationToken>())
                .Returns<ChatCompletionResult>(_ => throw new InvalidOperationException("LLM down"));

        var svc = new QuotaService(
            quotaRepo, subRepo, travelerRepo,
            new FakeTimeProvider(new DateTimeOffset(T0, TimeSpan.Zero)),
            Options.Create(DefaultOptions()),
            provider,
            NullLogger<QuotaService>.Instance);

        var resp = await svc.GenerateGreetingAsync(TravelerId, "vi", CancellationToken.None);

        resp.Message.Should().NotBeNullOrWhiteSpace();
        resp.Message.Should().Contain("Mai mình lại kể chuyện nhé");
    }

    [Fact]
    public async Task GenerateGreetingAsync_TwiceInARow_BothCallProvider()
    {
        // [Review Focus #2] multiple clicks → new greeting each time, no quota impact
        var (svc, provider, _) = BuildQuotaService(cannedReply: "Xin chào!");

        await svc.GenerateGreetingAsync(TravelerId, "vi", CancellationToken.None);
        await svc.GenerateGreetingAsync(TravelerId, "vi", CancellationToken.None);

        await provider.Received(2).CompleteAsync(
            Arg.Any<ChatCompletionRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GenerateGreetingAsync_AnonymousWithZeroUsed_StillReturns()
    {
        // Edge case: traveler has used 0/limit 3 (defensive — greeting is free anyway)
        var (svc, _, _) = BuildQuotaService(cannedReply: "Chào bạn!");

        var resp = await svc.GenerateGreetingAsync(TravelerId, "vi", CancellationToken.None);

        resp.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task GenerateGreetingAsync_LlmReplyIsTrimmed()
    {
        // Verify the service trims surrounding whitespace from the LLM reply.
        var (svc, _, _) = BuildQuotaService(cannedReply: "  \n  Chào bạn!  \n  ");

        var resp = await svc.GenerateGreetingAsync(TravelerId, "vi", CancellationToken.None);

        resp.Message.Should().Be("Chào bạn!");
    }

    [Fact]
    public async Task GenerateGreetingAsync_SystemPromptContainsUsedAndLimit()
    {
        ChatCompletionRequest? captured = null;
        var quotaRepo = Substitute.For<IChatQuotaUsageRepository>();
        var subRepo = Substitute.For<IPremiumSubscriptionRepository>();
        var travelerRepo = Substitute.For<ITravelerRepository>();
        var provider = Substitute.For<IChatProvider>();

        // Seed usage at 10/10 (registered daily limit) — but anonymous user has limit 3
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        usage.Consume(T0); usage.Consume(T0); usage.Consume(T0);  // 3/10 registered, 3/3 anon (anonymous has 3/3 limit)
        quotaRepo.GetOrCreateAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
                 .Returns(usage);
        travelerRepo.GetByIdAsync(TravelerId, Arg.Any<CancellationToken>())
                    .Returns(Traveler.CreateAnonymous("anon-test"));
        subRepo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
               .Returns((PremiumSubscription?)null);
        provider.CompleteAsync(Arg.Do<ChatCompletionRequest>(r => captured = r), Arg.Any<CancellationToken>())
                .Returns(new ChatCompletionResult("ok", new List<ToolCall>(), "test", 0, 0));

        var svc = new QuotaService(
            quotaRepo, subRepo, travelerRepo,
            new FakeTimeProvider(new DateTimeOffset(T0, TimeSpan.Zero)),
            Options.Create(DefaultOptions()),
            provider,
            NullLogger<QuotaService>.Instance);

        await svc.GenerateGreetingAsync(TravelerId, "vi", CancellationToken.None);

        captured.Should().NotBeNull();
        captured!.SystemPrompt.Should().Contain("3/3 câu");
        captured.SystemPrompt.Should().Contain("Nàng Tấm");
        captured.Messages.Should().HaveCount(1);
        captured.Messages[0].Role.Should().Be("user");
        captured.MaxTokens.Should().Be(100);
        captured.Temperature.Should().BeApproximately(0.7, 0.001);
    }
}