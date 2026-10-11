using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace WebApi.IntegrationTests;

/// <summary>V07: API admin búp bê ↔ model 3D ↔ mã QR (01-CONTRACTS C.3).</summary>
[Collection("api")]
public class DollAdminTests
{
    private readonly ViTaleApiFactory _factory;
    public DollAdminTests(ViTaleApiFactory factory) => _factory = factory;

    private Task<(HttpClient Client, Guid StaffId)> ManagerAsync() =>
        StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);

    private async Task<Guid> SeedDollAsync(Guid? modelId = null)
    {
        return await _factory.WithDbAsync(async db =>
        {
            var p = Product.Create($"Doll {Guid.NewGuid():N}"[..20], "Huế", ProductType.Doll);
            p.SetModel(modelId);
            db.Products.Add(p);
            await db.SaveChangesAsync();
            return p.Id;
        });
    }

    private async Task<Guid> SeedModelAsync(bool withFile)
    {
        return await _factory.WithDbAsync(async db =>
        {
            var c = Character.CreateEmpty($"Model {Guid.NewGuid():N}"[..20], null, null, "");
            if (withFile) c.AttachFile("https://r2.example/models/m.glb", "models/m.glb", 2048, DateTime.UtcNow);
            db.Characters.Add(c);
            await db.SaveChangesAsync();
            return c.Id;
        });
    }

    private async Task<DollToken> SeedTokenAsync(Guid productId, Guid? claimedBy = null)
    {
        return await _factory.WithDbAsync(async db =>
        {
            var t = new DollToken(productId, "VID-T" + Guid.NewGuid().ToString("N")[..20].ToUpperInvariant(), DateTime.UtcNow.AddYears(1));
            if (claimedBy.HasValue) t.Claim(claimedBy.Value);
            db.DollTokens.Add(t);
            await db.SaveChangesAsync();
            return t;
        });
    }

    private static async Task<string?> ErrorCode(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString();

    [Fact]
    public async Task ListDolls_IncludesDollWithoutModel()
    {
        var dollId = await SeedDollAsync();
        var (client, _) = await ManagerAsync();

        var res = await client.GetAsync("/api/v1/admin/dolls");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await res.Content.ReadFromJsonAsync<JsonElement>();
        var item = list.EnumerateArray().Single(d => d.GetProperty("productId").GetGuid() == dollId);
        item.GetProperty("model").ValueKind.Should().Be(JsonValueKind.Null);
        item.GetProperty("tokens").GetProperty("available").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task GenerateTokens_WithoutModel_Returns409()
    {
        var dollId = await SeedDollAsync();
        var (client, _) = await ManagerAsync();

        var res = await client.PostAsJsonAsync($"/api/v1/admin/dolls/{dollId}/tokens", new { count = 1 });
        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ErrorCode(res)).Should().Be("DOLL_HAS_NO_MODEL");
    }

    [Fact]
    public async Task GenerateTokens_ModelWithoutFile_Returns409()
    {
        var modelId = await SeedModelAsync(withFile: false);
        var dollId = await SeedDollAsync(modelId);
        var (client, _) = await ManagerAsync();

        var res = await client.PostAsJsonAsync($"/api/v1/admin/dolls/{dollId}/tokens", new { count = 1 });
        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ErrorCode(res)).Should().Be("DOLL_HAS_NO_MODEL");
    }

    [Fact]
    public async Task GenerateTokens_Ok()
    {
        var modelId = await SeedModelAsync(withFile: true);
        var dollId = await SeedDollAsync(modelId);
        var (client, staffId) = await ManagerAsync();

        var res = await client.PostAsJsonAsync($"/api/v1/admin/dolls/{dollId}/tokens", new { count = 3, batchLabel = "lo-1" });
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("batchLabel").GetString().Should().Be("lo-1");
        var tokens = body.GetProperty("tokens").EnumerateArray().ToList();
        tokens.Should().HaveCount(3);
        foreach (var t in tokens)
        {
            var token = t.GetProperty("token").GetString()!;
            t.GetProperty("qrUrl").GetString().Should().EndWith("/scan#t=" + Uri.EscapeDataString(token));
            t.GetProperty("status").GetString().Should().Be("Available");
        }

        var creators = await _factory.WithDbAsync<List<Guid?>>(db =>
            db.DollTokens.Where(t => t.DollId == dollId).Select(t => t.CreatedByStaffId).ToListAsync());
        creators.Should().HaveCount(3).And.OnlyContain(id => id == staffId);
    }

    [Fact]
    public async Task GenerateTokens_CountOutOfRange_Returns400()
    {
        var modelId = await SeedModelAsync(withFile: true);
        var dollId = await SeedDollAsync(modelId);
        var (client, _) = await ManagerAsync();

        var res = await client.PostAsJsonAsync($"/api/v1/admin/dolls/{dollId}/tokens", new { count = 501 });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ErrorCode(res)).Should().Be("VALIDATION_ERROR");
    }

    [Fact]
    public async Task RevokeToken_ChangesStatus_AndIsAudited()
    {
        var modelId = await SeedModelAsync(withFile: true);
        var dollId = await SeedDollAsync(modelId);
        var token = await SeedTokenAsync(dollId);
        var (client, staffId) = await ManagerAsync();

        var res = await client.PostAsJsonAsync($"/api/v1/admin/dolls/{dollId}/tokens/{token.Id}/revoke", new { reason = "in lỗi" });
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        var dto = await res.Content.ReadFromJsonAsync<JsonElement>();
        dto.GetProperty("status").GetString().Should().Be("Revoked");
        dto.GetProperty("revokeReason").GetString().Should().Be("in lỗi");

        var again = await client.PostAsJsonAsync($"/api/v1/admin/dolls/{dollId}/tokens/{token.Id}/revoke", new { reason = "x" });
        again.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var audit = await _factory.WithDbAsync(db => db.StaffAuditLogs
            .Where(l => l.Action == "token.revoked" && l.EntityId == token.Id.ToString())
            .Select(l => new { l.StaffId, l.Summary }).SingleAsync());
        audit.StaffId.Should().Be(staffId);
        audit.Summary.Should().Be("in lỗi");
        audit.Summary.Should().NotContain(token.Token);
    }

    [Fact]
    public async Task DeleteLinkedModel_Returns409_MODEL_IN_USE()
    {
        var modelId = await SeedModelAsync(withFile: true);
        await SeedDollAsync(modelId);
        var (client, _) = await ManagerAsync();

        var res = await client.DeleteAsync($"/api/v1/admin/models/{modelId}");
        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ErrorCode(res)).Should().Be("MODEL_IN_USE");
    }

    [Fact]
    public async Task LinkModelUsedByOtherDoll_Returns409()
    {
        var modelId = await SeedModelAsync(withFile: true);
        await SeedDollAsync(modelId);
        var otherDoll = await SeedDollAsync();
        var (client, _) = await ManagerAsync();

        var res = await client.PutAsJsonAsync($"/api/v1/admin/dolls/{otherDoll}/model", new { modelId });
        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ErrorCode(res)).Should().Be("MODEL_IN_USE");
    }

    [Fact]
    public async Task UnlinkModel_WithClaimedToken_Returns409()
    {
        var modelId = await SeedModelAsync(withFile: true);
        var dollId = await SeedDollAsync(modelId);
        await SeedTokenAsync(dollId, claimedBy: Guid.NewGuid());
        var (client, _) = await ManagerAsync();

        var res = await client.PutAsJsonAsync($"/api/v1/admin/dolls/{dollId}/model", new { modelId = (Guid?)null });
        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ErrorCode(res)).Should().Be("MODEL_IN_USE");
    }

    [Fact]
    public async Task LinkThenUnlinkModel_Works_WhenNoOwners()
    {
        var modelId = await SeedModelAsync(withFile: true);
        var dollId = await SeedDollAsync();
        var (client, _) = await ManagerAsync();

        var link = await client.PutAsJsonAsync($"/api/v1/admin/dolls/{dollId}/model", new { modelId });
        link.StatusCode.Should().Be(HttpStatusCode.OK, await link.Content.ReadAsStringAsync());
        (await link.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("model").GetProperty("id").GetGuid().Should().Be(modelId);

        var unlink = await client.PutAsJsonAsync($"/api/v1/admin/dolls/{dollId}/model", new { modelId = (Guid?)null });
        unlink.StatusCode.Should().Be(HttpStatusCode.OK);
        (await unlink.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("model").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task TokensList_MasksOwnerEmail()
    {
        var modelId = await SeedModelAsync(withFile: true);
        var dollId = await SeedDollAsync(modelId);
        var email = $"b{Guid.NewGuid():N}@example.com";
        var travelerId = await _factory.WithDbAsync(async db =>
        {
            var acc = PassportAccount.CreateWithEmailPassword(email, BCrypt.Net.BCrypt.HashPassword("UserTest123!", 4), "Bình");
            db.PassportAccounts.Add(acc);
            var tr = Traveler.CreateAnonymous("anon-" + Guid.NewGuid().ToString("N"));
            tr.LinkAccount(acc.Id);
            db.Travelers.Add(tr);
            await db.SaveChangesAsync();
            return tr.Id;
        });
        await SeedTokenAsync(dollId, claimedBy: travelerId);
        var (client, _) = await ManagerAsync();

        var res = await client.GetAsync($"/api/v1/admin/dolls/{dollId}/tokens?status=claimed");
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("total").GetInt32().Should().Be(1);
        var item = body.GetProperty("items")[0];
        item.GetProperty("status").GetString().Should().Be("Claimed");
        item.GetProperty("ownerEmailMasked").GetString().Should().Be("b***@example.com");
    }

    [Fact]
    public async Task ExportCsv_HasBomAndHeader()
    {
        var modelId = await SeedModelAsync(withFile: true);
        var dollId = await SeedDollAsync(modelId);
        var token = await SeedTokenAsync(dollId);
        var (client, _) = await ManagerAsync();

        var res = await client.GetAsync($"/api/v1/admin/dolls/{dollId}/tokens/export.csv");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        res.Content.Headers.ContentType!.MediaType.Should().Be("text/csv");
        var bytes = await res.Content.ReadAsByteArrayAsync();
        bytes.Take(3).Should().Equal(new byte[] { 0xEF, 0xBB, 0xBF });
        var text = System.Text.Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        text.Should().StartWith("token,qrUrl,status,batchLabel,generatedAt\n");
        text.Should().Contain(token.Token);
    }

    [Fact]
    public async Task Seeder_DoesNotOverwriteUploadedModelUrl()
    {
        const string uploaded = "https://r2.example/models/x.glb";
        await _factory.WithDbAsync(async db =>
        {
            await DatabaseSeeder.SeedAsync(db, true);
            var nangTam = await db.Characters.SingleAsync(c => c.Name == "Nàng Tấm");
            await db.Database.ExecuteSqlRawAsync("UPDATE characters SET model_url = {0} WHERE id = {1}", uploaded, nangTam.Id);
            return 0;
        });

        var after = await _factory.WithDbAsync(async db =>
        {
            db.ChangeTracker.Clear();
            await DatabaseSeeder.SeedAsync(db, true);
            return await db.Characters.AsNoTracking().Where(c => c.Name == "Nàng Tấm").Select(c => c.ModelUrl).SingleAsync();
        });
        after.Should().Be(uploaded);
    }

    // ── V27 §8: bulk + restore + delete (Q19–Q20) ──

    [Fact]
    public async Task QrBulkRevoke_ReportsSkipped()
    {
        var dollId = await SeedDollAsync(await SeedModelAsync(true));
        var a = await SeedTokenAsync(dollId);
        var b = await SeedTokenAsync(dollId);
        await _factory.WithDbAsync(async db =>
        {
            var tracked = await db.DollTokens.FindAsync(b.Id);
            tracked!.Revoke("sẵn", DateTime.UtcNow);
            await db.SaveChangesAsync();
            return 0;
        });

        var (client, _) = await ManagerAsync();
        var res = await client.PostAsJsonAsync("/api/v1/admin/qr/tokens/bulk-revoke",
            new { tokenIds = new[] { a.Id, b.Id }, reason = "lô in lỗi" });
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await res.Content.ReadFromJsonAsync<JsonElement>();
        dto.GetProperty("totalRequested").GetInt32().Should().Be(2);
        dto.GetProperty("succeeded").GetInt32().Should().Be(1);
        dto.GetProperty("skipped").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task QrRestore_RevokedNeverOwned_Ok()
    {
        var dollId = await SeedDollAsync(await SeedModelAsync(true));
        var t = await SeedTokenAsync(dollId);
        await _factory.WithDbAsync(async db =>
        {
            var tracked = await db.DollTokens.FindAsync(t.Id);
            tracked!.Revoke("test", DateTime.UtcNow);
            await db.SaveChangesAsync();
            return 0;
        });

        var (client, _) = await ManagerAsync();
        var res = await client.PostAsync($"/api/v1/admin/qr/tokens/{t.Id}/restore", null);
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await res.Content.ReadFromJsonAsync<JsonElement>();
        var token = dto.GetProperty("token");
        token.GetProperty("status").GetString().Should().Be("available");
    }

    [Fact]
    public async Task QrExportZip_HasPngSvgAndGuide()
    {
        var dollId = await SeedDollAsync(await SeedModelAsync(true));
        var a = await SeedTokenAsync(dollId);
        var b = await SeedTokenAsync(dollId);
        var (client, _) = await ManagerAsync();

        var res = await client.PostAsJsonAsync("/api/v1/admin/qr/export", new { tokenIds = new[] { a.Id, b.Id } });
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        using var zip = new System.IO.Compression.ZipArchive(await res.Content.ReadAsStreamAsync());
        var names = zip.Entries.Select(e => e.FullName).ToList();
        names.Should().Contain(new[] { "manifest.csv", "print-sheet.html", "HUONG-DAN-DESIGNER.txt" });
        names.Count(n => n.StartsWith("png/") && n.EndsWith(".png")).Should().Be(2);
        names.Count(n => n.StartsWith("svg/") && n.EndsWith(".svg")).Should().Be(2);
        var aPng = $"-{a.Token[^6..]}.png";
        names.Should().Contain(n => n.EndsWith(aPng));

        using (var png = zip.GetEntry(names.First(n => n.StartsWith("png/")))!.Open())
        {
            var sig = new byte[8];
            await png.ReadExactlyAsync(sig);
            sig.Should().Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        }
        using var sheet = new StreamReader(zip.GetEntry("print-sheet.html")!.Open());
        (await sheet.ReadToEndAsync()).Should().Contain("<svg");

        // V3-019: đã xuất ⇒ không xoá cứng được nữa.
        var del = await client.DeleteAsync($"/api/v1/admin/qr/tokens/{a.Id}");
        del.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task QrDelete_Fresh_Ok_AndExported_409()
    {
        var dollId = await SeedDollAsync(await SeedModelAsync(true));
        var fresh = await SeedTokenAsync(dollId);
        var exported = await SeedTokenAsync(dollId);
        await _factory.WithDbAsync(async db =>
        {
            var tracked = await db.DollTokens.FindAsync(exported.Id);
            tracked!.MarkExported(DateTime.UtcNow);
            await db.SaveChangesAsync();
            return 0;
        });

        var (client, _) = await ManagerAsync();

        var ok = await client.DeleteAsync($"/api/v1/admin/qr/tokens/{fresh.Id}");
        ok.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var blocked = await client.DeleteAsync($"/api/v1/admin/qr/tokens/{exported.Id}");
        blocked.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ErrorCode(blocked)).Should().Be("TOKEN_NOT_DELETABLE");
    }

    [Fact]
    public async Task QrTransfer_ToRegisteredEmail_Ok_SetsActiveDoll()
    {
        var dollId = await SeedDollAsync(await SeedModelAsync(true));
        // Chuẩn bị: token đã claim bởi 1 traveler, có account mới đăng ký.
        var oldOwner = Guid.NewGuid();
        var token = await SeedTokenAsync(dollId, claimedBy: oldOwner);
        var targetEmail = $"transfer-target-{Guid.NewGuid():N}@example.com";
        var (newOwnerTravelerId, _) = await SeedRegisteredAccountAsync(targetEmail);

        var (client, _) = await ManagerAsync();
        var res = await client.PostAsJsonAsync(
            $"/api/v1/admin/qr/tokens/{token.Id}/transfer",
            new { email = targetEmail, reason = "support: user yêu cầu" });
        res.StatusCode.Should().Be(HttpStatusCode.OK);

        // Token đã đổi chủ, mã mới lưu UserId.
        var currentOwner = await _factory.WithDbAsync(db =>
            db.DollTokens.Where(t => t.Id == token.Id).Select(t => t.UserId).SingleAsync());
        currentOwner.Should().Be(newOwnerTravelerId);

        // Chủ mới được set ActiveDollId = búp bê này.
        var active = await _factory.WithDbAsync(db =>
            db.Travelers.Where(t => t.Id == newOwnerTravelerId).Select(t => t.ActiveDollId).SingleAsync());
        active.Should().Be(dollId);
    }

    [Fact]
    public async Task QrTransfer_UnknownEmail_Returns404()
    {
        var dollId = await SeedDollAsync(await SeedModelAsync(true));
        var oldOwner = Guid.NewGuid();
        var token = await SeedTokenAsync(dollId, claimedBy: oldOwner);

        var (client, _) = await ManagerAsync();
        var res = await client.PostAsJsonAsync(
            $"/api/v1/admin/qr/tokens/{token.Id}/transfer",
            new { email = "nobody@nowhere.invalid", reason = "test" });
        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ErrorCode(res)).Should().Be("TRANSFER_TARGET_NOT_FOUND");
    }

    /// <summary>Helper: tạo PassportAccount + Traveler đã email-verified.</summary>
    [Fact]
    public async Task QrTokensList_HasFullOwnerEmail_TokenAndCounts()
    {
        var dollId = await SeedDollAsync();
        var email = $"own{Guid.NewGuid():N}@example.com"[..30] + "@example.com";
        var (travelerId, _) = await SeedRegisteredAccountAsync(email);
        var claimed = await SeedTokenAsync(dollId, claimedBy: travelerId);
        await SeedTokenAsync(dollId);
        var (client, _) = await ManagerAsync();

        var res = await client.GetAsync($"/api/v1/admin/qr/tokens?productId={dollId}&status=claimed");
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("total").GetInt32().Should().Be(1);
        var item = body.GetProperty("items")[0];
        item.GetProperty("ownerEmail").GetString().Should().Be(email);
        item.GetProperty("ownerEmailMasked").GetString().Should().StartWith("o***@");
        item.GetProperty("token").GetString().Should().Be(claimed.Token);
        item.GetProperty("qrUrl").GetString().Should().EndWith("/scan#t=" + claimed.Token);
        var counts = body.GetProperty("counts");
        counts.GetProperty("total").GetInt32().Should().Be(2);
        counts.GetProperty("claimed").GetInt32().Should().Be(1);
        counts.GetProperty("available").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task QrCreateBatch_GeneratesTokens_AndListShowsCounts()
    {
        var modelId = await SeedModelAsync(withFile: true);
        var dollId = await SeedDollAsync(modelId);
        var (client, _) = await ManagerAsync();

        var res = await client.PostAsJsonAsync("/api/v1/admin/qr/batches", new { productId = dollId, count = 3, label = "Lô thử" });
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());

        var dup = await client.PostAsJsonAsync("/api/v1/admin/qr/batches", new { productId = dollId, count = 1, label = "Lô thử" });
        dup.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var list = await client.GetFromJsonAsync<JsonElement>($"/api/v1/admin/qr/batches?productId={dollId}");
        var batch = list.GetProperty("items")[0];
        batch.GetProperty("label").GetString().Should().Be("Lô thử");
        batch.GetProperty("totalCount").GetInt32().Should().Be(3);
        batch.GetProperty("available").GetInt32().Should().Be(3);
    }

    private async Task<(Guid TravelerId, string Email)> SeedRegisteredAccountAsync(string email)
    {
        return await _factory.WithDbAsync(async db =>
        {
            var acc = PassportAccount.CreateWithEmailPassword(email,
                BCrypt.Net.BCrypt.HashPassword("IntegrationTest123!", 4), "Transfer Target");
            acc.MarkEmailVerified();
            db.PassportAccounts.Add(acc);
            var t = Traveler.CreateAnonymous($"itest-{Guid.NewGuid():N}");
            t.LinkAccount(acc.Id);
            db.Travelers.Add(t);
            await db.SaveChangesAsync();
            return (t.Id, email);
        });
    }
}
