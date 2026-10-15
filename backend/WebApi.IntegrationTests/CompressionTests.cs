using System.IO.Compression;
using System.Text.Json;
using Domain.Entities;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace WebApi.IntegrationTests;

/// <summary>V4-11: JSON nén brotli/gzip theo Accept-Encoding; SSE không nén (chữ vẫn về từng sự kiện).</summary>
[Collection("api")]
public class CompressionTests
{
    private readonly ViTaleApiFactory _factory;
    public CompressionTests(ViTaleApiFactory factory) => _factory = factory;

    private async Task<HttpResponseMessage> GetAsync(string path, string? acceptEncoding)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, path);
        if (acceptEncoding is not null) req.Headers.TryAddWithoutValidation("Accept-Encoding", acceptEncoding);
        return await _factory.CreateClient().SendAsync(req, HttpCompletionOption.ResponseHeadersRead);
    }

    [Fact]
    public async Task Json_Brotli_WhenAccepted_AndStillValidJson()
    {
        var res = await GetAsync("/api/v1/collections", "br");

        res.Content.Headers.ContentEncoding.Should().Equal("br");
        res.Headers.Vary.Should().Contain("Accept-Encoding");
        await using var br = new BrotliStream(await res.Content.ReadAsStreamAsync(), CompressionMode.Decompress);
        var act = async () => await JsonDocument.ParseAsync(br);
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Json_Gzip_WhenAccepted()
    {
        var res = await GetAsync("/api/v1/collections", "gzip");

        res.Content.Headers.ContentEncoding.Should().Equal("gzip");
    }

    [Fact]
    public async Task Json_NotCompressed_WithoutAcceptEncoding()
    {
        var res = await GetAsync("/api/v1/collections", null);

        res.Content.Headers.ContentEncoding.Should().BeEmpty();
    }

    [Fact]
    public async Task Sse_NeverCompressed()
    {
        const string topic = "Nón ba tầm Bắc Bộ three-tier conical hat";
        await _factory.WithDbAsync(async db =>
        {
            if (!await db.HanoiKnowledges.AnyAsync(k => k.Topic == topic && k.Language == "vi"))
            {
                db.HanoiKnowledges.Add(HanoiKnowledge.Create("culture", topic, "Nón ba tầm là gì?", "Nón.", "vi"));
                await db.SaveChangesAsync();
            }
            return 0;
        });

        var res = await GetAsync("/api/v1/chat/accessory/nonBaTam?language=vi", "br");

        res.Content.Headers.ContentType!.MediaType.Should().Be("text/event-stream");
        res.Content.Headers.ContentEncoding.Should().BeEmpty();
    }
}
