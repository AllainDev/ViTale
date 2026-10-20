using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Application.Interfaces.Services;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace WebApi.IntegrationTests;

/// <summary>
/// V4-13 (S9): thư gửi khách không chứa tên tự nhập; 1 địa chỉ nhận tối đa 3 thư / 24 giờ từ các nguồn khách tự kích
/// (đăng ký, gửi lại xác minh, xác nhận phiếu). Bị chặn ⇒ không gửi, phản hồi giữ nguyên.
/// </summary>
[Collection("api")]
public class EmailThrottleTests
{
    private readonly ViTaleApiFactory _factory;
    public EmailThrottleTests(ViTaleApiFactory factory) => _factory = factory;

    private sealed class CapturingEmail(IConfiguration cfg) : SmtpEmailService(cfg, NullLogger<SmtpEmailService>.Instance)
    {
        public ConcurrentQueue<(string To, string Subject, string Body)> Sent { get; } = new();

        protected override Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct)
        {
            Sent.Enqueue((toEmail, subject, htmlBody));
            return Task.FromResult(true);
        }
    }

    /// <summary>Mỗi request 1 IP giả khác nhau ⇒ không vướng giới hạn theo IP (kẻ xấu đổi IP cũng vậy).</summary>
    private sealed class RotatingIpStartupFilter : IStartupFilter
    {
        private int _n;
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (ctx, nextMw) =>
            {
                var n = Interlocked.Increment(ref _n);
                ctx.Connection.RemoteIpAddress = IPAddress.Parse($"198.51.{(n >> 8) & 255}.{n & 255}");
                await nextMw();
            });
            next(app);
        };
    }

    private (WebApplicationFactory<Program> Host, CapturingEmail Email) NewHost()
    {
        CapturingEmail? email = null;
        var host = _factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<IEmailService>();
            s.AddSingleton<IEmailService>(sp => email ??= new CapturingEmail(sp.GetRequiredService<IConfiguration>()));
            s.AddSingleton<IStartupFilter, RotatingIpStartupFilter>();
        }));
        _ = host.CreateClient();
        return (host, (CapturingEmail)host.Services.GetRequiredService<IEmailService>());
    }

    private static string NewEmail() => $"itest-throttle-{Guid.NewGuid():N}@example.com";

    private static string Hash(string email) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant())));

    private static object RequestBody(string email, string name = "Anna") => new
    {
        type = "Other", name, email, contactChannel = "email", language = "en",
        message = "Hello, I have a question about your dolls.", website = "",
    };

    private static int CountTo(CapturingEmail e, string email) =>
        e.Sent.Count(m => string.Equals(m.To.Trim(), email.Trim(), StringComparison.OrdinalIgnoreCase));

    [Fact]
    public async Task Requests_FourTimes_SameEmail_AllSaved_OnlyThreeConfirmations_FourStaffNotices()
    {
        var (host, email) = NewHost();
        var to = NewEmail();
        var client = host.CreateClient();

        for (var i = 0; i < 4; i++)
            (await client.PostAsJsonAsync("/api/v1/requests", RequestBody(to))).StatusCode.Should().Be(HttpStatusCode.Created);

        var saved = await _factory.WithDbAsync(db => db.CustomerRequests.CountAsync(r => r.Email == to));
        saved.Should().Be(4);
        CountTo(email, to).Should().Be(3);
        email.Sent.Count(m => m.Body.Contains(to) && !string.Equals(m.To, to, StringComparison.OrdinalIgnoreCase)).Should().Be(4);
    }

    [Fact]
    public async Task Register_ThenThreeResends_SendsThree_BlockedResendKeepsToken()
    {
        var (host, email) = NewHost();
        var to = NewEmail();
        var client = host.CreateClient();

        (await client.PostAsJsonAsync("/api/v1/auth/register",
            new { email = to, password = "IntegrationTest123!", fullName = "Visit cheap-pills.example now", language = "en" }))
            .IsSuccessStatusCode.Should().BeTrue();
        for (var i = 0; i < 2; i++)
            (await client.PostAsJsonAsync("/api/v1/auth/resend-verification", new { email = to })).StatusCode.Should().Be(HttpStatusCode.OK);
        var tokenBefore = await _factory.WithDbAsync(db => db.PassportAccounts.Where(a => a.Email == to).Select(a => a.EmailVerificationToken).SingleAsync());

        var blocked = await client.PostAsJsonAsync("/api/v1/auth/resend-verification", new { email = to });

        blocked.StatusCode.Should().Be(HttpStatusCode.OK);
        CountTo(email, to).Should().Be(3);
        var tokenAfter = await _factory.WithDbAsync(db => db.PassportAccounts.Where(a => a.Email == to).Select(a => a.EmailVerificationToken).SingleAsync());
        tokenAfter.Should().Be(tokenBefore);
        email.Sent.Should().NotContain(m => m.Body.Contains("cheap-pills"));
    }

    [Fact]
    public async Task ForgotPassword_FourTimes_SendsThree_BlockedKeepsToken()
    {
        var (host, email) = NewHost();
        var to = NewEmail();
        await _factory.WithDbAsync(async db =>
        {
            var a = PassportAccount.CreateWithEmailPassword(to, "x", "Reset");
            a.MarkEmailVerified();
            db.PassportAccounts.Add(a);
            return await db.SaveChangesAsync();
        });
        var client = host.CreateClient();
        for (var i = 0; i < 3; i++)
            (await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = to })).StatusCode.Should().Be(HttpStatusCode.OK);
        var tokenBefore = await _factory.WithDbAsync(db => db.PassportAccounts.Where(a => a.Email == to).Select(a => a.PasswordResetToken).SingleAsync());

        (await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = to })).StatusCode.Should().Be(HttpStatusCode.OK);

        CountTo(email, to).Should().Be(3, "FINDINGS V4-008: thư đặt lại mật khẩu cũng đếm theo địa chỉ nhận");
        (await _factory.WithDbAsync(db => db.PassportAccounts.Where(a => a.Email == to).Select(a => a.PasswordResetToken).SingleAsync()))
            .Should().Be(tokenBefore);
    }

    [Fact]
    public async Task CaseAndWhitespace_CountTogether()
    {
        using var scope = _factory.Services.CreateScope();
        var throttle = scope.ServiceProvider.GetRequiredService<EmailRecipientThrottle>();
        var local = $"itest-case-{Guid.NewGuid():N}";

        (await throttle.TryAcquireAsync($" {local.ToUpperInvariant()}@X.com", default)).Should().BeTrue();
        (await throttle.TryAcquireAsync($"{local}@x.com ", default)).Should().BeTrue();
        (await throttle.TryAcquireAsync($"{local}@x.com", default)).Should().BeTrue();
        (await throttle.TryAcquireAsync($"{local}@X.COM", default)).Should().BeFalse();
    }

    [Fact]
    public async Task OldSends_OutsideWindow_DoNotCount()
    {
        var to = NewEmail();
        using var scope = _factory.Services.CreateScope();
        var throttle = scope.ServiceProvider.GetRequiredService<EmailRecipientThrottle>();
        for (var i = 0; i < 3; i++) (await throttle.TryAcquireAsync(to, default)).Should().BeTrue();
        (await throttle.TryAcquireAsync(to, default)).Should().BeFalse();

        var h = Hash(to);
        await _factory.WithDbAsync(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE email_send_log SET sent_at = now() - interval '25 hours' WHERE recipient_hash = {h}"));

        (await throttle.TryAcquireAsync(to, default)).Should().BeTrue();
    }

    [Fact]
    public void CustomerTemplates_HaveNoNamePlaceholder_StaffTemplateKeepsIt()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "Templates", "Emails");
        foreach (var t in new[] { "Verification", "PasswordReset", "Welcome", "RequestReceived" })
            foreach (var lang in new[] { "en", "vi" })
            {
                var html = File.ReadAllText(Path.Combine(dir, $"{t}.{lang}.html"));
                html.Should().NotContain("{{FullName}}", $"{t}.{lang}").And.NotContain("{{Name}}", $"{t}.{lang}");
            }
        File.ReadAllText(Path.Combine(dir, "RequestStaffNotify.html")).Should().Contain("{{Name}}");
    }

    [Fact]
    public async Task RequestConfirmation_DoesNotContainTypedName()
    {
        var (host, email) = NewHost();
        var to = NewEmail();

        (await host.CreateClient().PostAsJsonAsync("/api/v1/requests", RequestBody(to, name: "WIN A PRIZE at scam.example")))
            .StatusCode.Should().Be(HttpStatusCode.Created);

        var mine = email.Sent.Where(m => string.Equals(m.To, to, StringComparison.OrdinalIgnoreCase)).ToList();
        mine.Should().ContainSingle();
        mine[0].Body.Should().NotContain("scam.example").And.Contain("Thank you!");
    }
}
