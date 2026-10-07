using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

/// <summary>V3-01: nhập mã QR đã in — xem trước + xác nhận.</summary>
[Collection("api")]
public class QrImportTests
{
    private readonly ViTaleApiFactory _factory;
    public QrImportTests(ViTaleApiFactory factory) => _factory = factory;

    /// <summary>Búp bê + <paramref name="existing"/> mã đã có trong DB (chưa có lô) + <paramref name="fresh"/> mã ký hợp lệ chưa có trong DB.</summary>
    private async Task<(Guid DollId, List<string> Existing, List<string> Fresh)> SeedAsync(int existing, int fresh)
    {
        _ = _factory.CreateClient();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
        var tokens = scope.ServiceProvider.GetRequiredService<ITokenService>();

        var doll = Product.Create($"Import {Guid.NewGuid():N}"[..20], "Huế", ProductType.Doll);
        db.Products.Add(doll);
        await db.SaveChangesAsync();

        var ex = (await tokens.GenerateTokensAsync(doll.Id, existing, null, null)).Select(t => t.Token).ToList();
        // Mã "mới": ký bằng thuật toán thật rồi xoá khỏi DB ⇒ hợp lệ nhưng chưa tồn tại.
        var fr = (await tokens.GenerateTokensAsync(doll.Id, fresh, null, null)).Select(t => t.Token).ToList();
        await db.DollTokens.Where(t => fr.Contains(t.Token)).ExecuteDeleteAsync();
        return (doll.Id, ex, fr);
    }

    private static MultipartFormDataContent Form(Guid dollId, string csv)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray());
        file.Headers.ContentType = new("text/csv");
        form.Add(file, "file", "danh-sach-ma.csv");
        form.Add(new StringContent(dollId.ToString()), "productId");
        return form;
    }

    private static string Tamper(string token) =>
        token[..^1] + (token[^1] == 'A' ? 'B' : 'A');

    [Fact]
    public async Task Preview_then_commit_creates_and_attaches_and_is_idempotent()
    {
        var (dollId, existing, fresh) = await SeedAsync(existing: 3, fresh: 3);
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);

        var lines = new List<string> { "stt,token" };
        lines.AddRange(fresh.Select((t, i) => $"{i},{t}"));
        lines.Add($"x,{fresh[0]}");
        lines.Add($"x,{fresh[1].ToLowerInvariant()}");
        lines.Add($"x,{Tamper(existing[0])}");
        lines.Add("x,NOT-A-TOKEN");
        lines.AddRange(existing.Select(t => $"x,{t}"));
        var csv = string.Join("\r\n", lines);

        var res = await client.PostAsync("/api/v1/admin/qr/import/preview", Form(dollId, csv));
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        var body = await res.Content.ReadAsStringAsync();
        var preview = JsonDocument.Parse(body).RootElement;
        var counts = preview.GetProperty("counts");
        counts.GetProperty("new").GetInt32().Should().Be(3);
        counts.GetProperty("attach").GetInt32().Should().Be(3);
        counts.GetProperty("duplicateInFile").GetInt32().Should().Be(2);
        counts.GetProperty("invalidSignature").GetInt32().Should().Be(1);
        counts.GetProperty("invalidFormat").GetInt32().Should().Be(1);
        counts.GetProperty("conflict").GetInt32().Should().Be(0);
        preview.GetProperty("rows").GetArrayLength().Should().Be(10);
        foreach (var t in fresh.Concat(existing)) body.Should().NotContain(t, "preview không được trả mã đầy đủ");
        var previewId = preview.GetProperty("previewId").GetGuid();

        var commit = await client.PostAsJsonAsync("/api/v1/admin/qr/import/commit",
            new { previewId, batchLabel = "Lô 01 — Test", note = "itest" });
        commit.StatusCode.Should().Be(HttpStatusCode.OK, await commit.Content.ReadAsStringAsync());
        var result = JsonDocument.Parse(await commit.Content.ReadAsStringAsync()).RootElement;
        result.GetProperty("created").GetInt32().Should().Be(3);
        result.GetProperty("attached").GetInt32().Should().Be(3);
        var batchId = result.GetProperty("batchId").GetGuid();

        await _factory.WithDbAsync(async db =>
        {
            var inBatch = await db.DollTokens.Where(t => t.BatchId == batchId).ToListAsync();
            inBatch.Should().HaveCount(6).And.OnlyContain(t => t.DollId == dollId && t.BatchLabel == "Lô 01 — Test");
            inBatch.Should().OnlyContain(t => t.StatusAt(DateTime.UtcNow) == DollTokenStatus.Available);
            (await db.DollTokenBatches.SingleAsync(b => b.Id == batchId)).TotalCount.Should().Be(6);
            var ids = inBatch.Select(t => t.Id).ToList();
            (await db.DollTokenEvents.CountAsync(e => ids.Contains(e.TokenId) && e.Kind == "created")).Should().Be(3);
            (await db.DollTokenEvents.CountAsync(e => ids.Contains(e.TokenId) && e.Kind == "noted")).Should().Be(3);
            (await db.StaffAuditLogs.AnyAsync(a => a.Action == "qr.import" && a.EntityId == batchId.ToString())).Should().BeTrue();
            return 0;
        });

        // Commit lại ⇒ 410.
        var again = await client.PostAsJsonAsync("/api/v1/admin/qr/import/commit", new { previewId, batchLabel = "Lô khác" });
        again.StatusCode.Should().Be(HttpStatusCode.Gone);
        (await again.Content.ReadAsStringAsync()).Should().Contain("IMPORT_PREVIEW_EXPIRED");

        // Xem trước lại cùng mã hợp lệ ⇒ toàn existsSameBatch.
        var csv2 = "token\n" + string.Join("\n", fresh.Concat(existing));
        var res2 = await client.PostAsync("/api/v1/admin/qr/import/preview", Form(dollId, csv2));
        var counts2 = JsonDocument.Parse(await res2.Content.ReadAsStringAsync()).RootElement.GetProperty("counts");
        counts2.GetProperty("existsSameBatch").GetInt32().Should().Be(6);
        counts2.GetProperty("new").GetInt32().Should().Be(0);
        counts2.GetProperty("attach").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task Token_of_another_doll_is_conflict()
    {
        var (_, existing, _) = await SeedAsync(existing: 1, fresh: 0);
        var (otherDoll, _, _) = await SeedAsync(existing: 0, fresh: 0);
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);

        var res = await client.PostAsync("/api/v1/admin/qr/import/preview", Form(otherDoll, $"token\n{existing[0]}"));

        var counts = JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement.GetProperty("counts");
        counts.GetProperty("conflict").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task File_without_token_column_is_400()
    {
        var (dollId, _, _) = await SeedAsync(0, 0);
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);

        var res = await client.PostAsync("/api/v1/admin/qr/import/preview", Form(dollId, "stt,ma\n1,x"));

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Content.ReadAsStringAsync()).Should().Contain("IMPORT_FILE_INVALID");
    }

    [Fact]
    public async Task Admin_role_is_forbidden()
    {
        var (dollId, _, _) = await SeedAsync(0, 0);
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);

        var res = await client.PostAsync("/api/v1/admin/qr/import/preview", Form(dollId, "token\n"));

        res.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Missing_staff_header_is_blocked()
    {
        var (dollId, _, _) = await SeedAsync(0, 0);
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        client.DefaultRequestHeaders.Remove("X-ViTale-Staff");

        var res = await client.PostAsync("/api/v1/admin/qr/import/preview", Form(dollId, "token\n"));

        res.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await res.Content.ReadAsStringAsync()).Should().Contain("CSRF_HEADER_MISSING");
    }

    [Fact]
    public async Task Commit_by_another_staff_is_expired()
    {
        var (dollId, _, fresh) = await SeedAsync(0, 1);
        var (owner, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        var (other, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);

        var res = await owner.PostAsync("/api/v1/admin/qr/import/preview", Form(dollId, $"token\n{fresh[0]}"));
        var previewId = JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement.GetProperty("previewId").GetGuid();

        var commit = await other.PostAsJsonAsync("/api/v1/admin/qr/import/commit", new { previewId, batchLabel = "X" });

        commit.StatusCode.Should().Be(HttpStatusCode.Gone);
    }
}
