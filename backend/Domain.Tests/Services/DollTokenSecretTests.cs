using FluentAssertions;
using Infrastructure.Services;
using Microsoft.Extensions.Configuration;

namespace Domain.Tests.Services;

/// <summary>TASK-22: secret ký QR búp bê phải fail-closed và ưu tiên biến môi trường.</summary>
public class DollTokenSecretTests
{
    private const string Good = "a-real-secret-that-is-definitely-longer-than-32-chars";

    private static IConfiguration Config(params (string Key, string Value)[] pairs) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(pairs.ToDictionary(p => p.Key, p => (string?)p.Value))
            .Build();

    private static Func<string, string?> Env(string? value) => _ => value;

    [Fact]
    public void EnvironmentVariable_WinsOverFileConfiguration()
    {
        var cfg = Config(("DollToken:HmacSecret", "file-value-also-longer-than-thirty-two-chars"));
        DollTokenSecret.Resolve(cfg, Env(Good)).Should().Be(Good,
            "appsettings*.json nằm trong repo công khai nên không được che biến môi trường");
    }

    [Fact]
    public void FallsBackToConfiguration_WhenEnvIsMissing() =>
        DollTokenSecret.Resolve(Config(("DollToken:HmacSecret", Good)), Env(null)).Should().Be(Good);

    [Fact]
    public void Throws_WhenNothingIsConfigured() =>
        FluentActions.Invoking(() => DollTokenSecret.Resolve(Config(), Env(null)))
            .Should().Throw<InvalidOperationException>().WithMessage("*not configured*");

    [Fact]
    public void BlankEnv_DoesNotCountAsConfigured() =>
        FluentActions.Invoking(() => DollTokenSecret.Resolve(Config(), Env("   ")))
            .Should().Throw<InvalidOperationException>().WithMessage("*not configured*");

    [Fact]
    public void Throws_WhenTooShort() =>
        FluentActions.Invoking(() => DollTokenSecret.Resolve(Config(), Env("too-short")))
            .Should().Throw<InvalidOperationException>().WithMessage("*at least 32*Current length: 9*");

    [Theory]
    [InlineData("CHANGE-ME-IN-PRODUCTION-this-must-be-at-least-32-bytes-long-random-string")]
    [InlineData("CHANGE_ME_generate_a_random_48_byte_base64_value")]
    public void Throws_OnPublishedPlaceholders(string placeholder) =>
        FluentActions.Invoking(() => DollTokenSecret.Resolve(Config(), Env(placeholder)))
            .Should().Throw<InvalidOperationException>().WithMessage("*placeholder*");
}
