using FluentAssertions;
using Npgsql;

namespace WebApi.IntegrationTests;

/// <summary>V4-24 (L9): chuỗi kết nối dạng URI mặc định SSL bắt buộc, trừ máy dev nội bộ; `?sslmode=` ghi đè.</summary>
public class ConnectionStringTests
{
    [Theory]
    [InlineData("postgres://u:p@ep-x.neon.tech/db", SslMode.Require)]
    [InlineData("postgresql://u:p@db.example.com:6543/db", SslMode.Require)]
    [InlineData("postgres://u:p@localhost/db", SslMode.Prefer)]
    [InlineData("postgres://u:p@127.0.0.1:5432/db", SslMode.Prefer)]
    [InlineData("postgres://u:p@[::1]/db", SslMode.Prefer)]
    [InlineData("postgres://u:p@vitale_db/db", SslMode.Prefer)]
    [InlineData("postgres://u:p@ep-x.neon.tech/db?sslmode=disable", SslMode.Disable)]
    [InlineData("postgres://u:p@localhost/db?sslmode=require", SslMode.Require)]
    public void Uri_DefaultsToRequire_ExceptLocalHosts(string uri, SslMode expected) =>
        new NpgsqlConnectionStringBuilder(Program.NormalizePostgresConnectionString(uri)).SslMode.Should().Be(expected);

    [Fact]
    public void KeyValueString_IsUnchanged() =>
        Program.NormalizePostgresConnectionString("Host=h;Database=d;SSL Mode=Disable").Should().Be("Host=h;Database=d;SSL Mode=Disable");
}
