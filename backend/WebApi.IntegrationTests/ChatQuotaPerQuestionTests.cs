using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

/// <summary>
/// V4-04 (F11): lượt = số câu hỏi gửi thành công trong 24 giờ, không quy đổi token.
/// Mặc định sản phẩm (không ghim env): tài khoản thường 3 câu (chủ dự án chốt 15/10), Premium / chủ búp bê 30.
/// </summary>
[Collection("api")]
public class ChatQuotaPerQuestionTests
{
    private const int MemberLimit = 3;
    private const int PremiumLimit = 30;
    private const int LongAnswerTokens = 15000; // > CHAT_TOKENS_PER_QUESTION (5000) ⇒ trước đây trừ 3 lượt
    private readonly ViTaleApiFactory _factory;
    public ChatQuotaPerQuestionTests(ViTaleApiFactory factory) => _factory = factory;

    private Task<Traveler> MemberAsync() => _factory.WithDbAsync(async db =>
    {
        var account = PassportAccount.CreateWithEmailPassword($"itest-quota-{Guid.NewGuid():N}@example.com", "x", "Quota");
        account.MarkEmailVerified();
        var traveler = Traveler.CreateAnonymous($"itest-{Guid.NewGuid():N}");
        traveler.LinkAccount(account.Id);
        db.PassportAccounts.Add(account);
        db.Travelers.Add(traveler);
        await db.SaveChangesAsync();
        return traveler;
    });

    private async Task<T> WithQuotaAsync<T>(Func<IChatQuotaService, Task<T>> action)
    {
        using var scope = _factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<IChatQuotaService>());
    }

    /// <summary>Một câu hỏi thành công với câu trả lời dài.</summary>
    private Task AskAsync(Traveler t) => WithQuotaAsync(async q =>
    {
        var ticket = await q.BeginAsync(t, null, default);
        await q.RecordTokensAsync(ticket, LongAnswerTokens, default);
        return 0;
    });

    private Task<Application.DTOs.Chat.ChatQuotaDto> StatusAsync(Traveler t) => WithQuotaAsync(q => q.GetStatusAsync(t, null, default));

    [Fact]
    public async Task LongAnswers_EachCostOneQuestion_ThenLimitReached()
    {
        var t = await MemberAsync();

        for (var i = 0; i < MemberLimit; i++) await AskAsync(t);

        var act = () => AskAsync(t);
        (await act.Should().ThrowAsync<AppException>()).Which.Code.Should().Be("CHAT_DAILY_LIMIT_REACHED");
    }

    [Fact]
    public async Task AfterOneLongQuestion_UsedOne()
    {
        var t = await MemberAsync();

        await AskAsync(t);

        var s = await StatusAsync(t);
        s.Limit.Should().Be(MemberLimit);
        s.Used.Should().Be(1);
        s.Remaining.Should().Be(MemberLimit - 1);
    }

    [Fact]
    public async Task Refund_GivesTheQuestionBack()
    {
        var t = await MemberAsync();

        await WithQuotaAsync(async q =>
        {
            var ticket = await q.BeginAsync(t, null, default);
            await q.RefundAsync(ticket, 0, default);
            return 0;
        });

        (await StatusAsync(t)).Remaining.Should().Be(MemberLimit);
    }

    [Fact]
    public async Task WindowOlderThan24h_ResetsQuota()
    {
        var t = await MemberAsync();
        await AskAsync(t);

        await _factory.WithDbAsync(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE chat_quota_usage SET window_started_at = now() - interval '25 hours' WHERE traveler_id = {t.Id}"));

        (await StatusAsync(t)).Remaining.Should().Be(MemberLimit);
    }

    [Fact]
    public async Task DollOwner_UsesPremiumLimit_CountedPerQuestion()
    {
        var t = await MemberAsync();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
            var model = Character.CreateEmpty($"Quota {Guid.NewGuid():N}"[..20], null, null, "");
            model.AttachFile("https://r2.example/models/quota-test.glb", "models/quota-test.glb", 2048, DateTime.UtcNow);
            db.Characters.Add(model);
            var doll = Product.Create($"Doll {Guid.NewGuid():N}"[..20], "Huế", ProductType.Doll);
            doll.SetModel(model.Id);
            db.Products.Add(doll);
            await db.SaveChangesAsync();
            var token = (await scope.ServiceProvider.GetRequiredService<ITokenService>().GenerateTokensAsync(doll.Id, 1, "itest", null))[0].Token;
            await scope.ServiceProvider.GetRequiredService<IDollOwnershipService>().ClaimAsync(t.Id, token, null, default);
        }

        await AskAsync(t);
        await AskAsync(t);

        var s = await StatusAsync(t);
        s.IsPremium.Should().BeTrue();
        s.Limit.Should().Be(PremiumLimit);
        s.Used.Should().Be(2);
        s.Remaining.Should().Be(PremiumLimit - 2);
    }
}
