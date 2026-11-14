using Application.DTOs;
using Application.Tests.Fixtures;
using Application.Interfaces.Services;
using Domain.Entities;
using Infrastructure.Persistence;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace Application.Tests.Services;

/// <summary>
/// Integration tests for <see cref="HanoiKnowledgeService"/>.
/// These run against a real, throwaway Postgres container (Testcontainers, see
/// <see cref="PostgresFixture"/>) because EF Core's InMemory provider does not
/// support <c>FromSqlRaw</c>, and Postgres is the only provider that can evaluate
/// <c>tsvector @@ tsquery</c>. The dev database is never touched.
/// Each test seeds its own rows under a unique category so tests do not collide.
/// </summary>
[Collection("postgres")]
public class HanoiKnowledgeServiceTests
{
    private readonly PostgresFixture _postgres;

    public HanoiKnowledgeServiceTests(PostgresFixture postgres) => _postgres = postgres;

    private static string UniqueCategory(string suffix) => $"test_{Guid.NewGuid():N}_{suffix}";

    private ApplicationDbContext CreateDbContext() => _postgres.CreateDbContext();

    private static async Task<string> SeedAsync(
        ApplicationDbContext db, params HanoiKnowledge[] entries)
    {
        db.HanoiKnowledges.AddRange(entries);
        await db.SaveChangesAsync();
        return entries[0].Category; // tests share a category within one fixture
    }

    [Fact]
    public async Task SearchAsync_ReturnsTopK_OrderedByRank()
    {
        // Both rows match both words with equal IDF score; the ts_rank
        // tie-break puts 'Pho' first (more mentions of "restaurant").
        var category = UniqueCategory("topk");
        await using var db = CreateDbContext();
        await SeedAsync(db,
            HanoiKnowledge.Create(category, "Pho", "Best pho?", "Pho Thìn is great restaurant restaurant restaurant.", "en", "pho,thìn,restaurant"),
            HanoiKnowledge.Create(category, "Bun cha", "Where for bun cha?", "Bún chả restaurant near Pho Thìn.", "en", "bun,cha,restaurant,pho"));
        var sut = new HanoiKnowledgeService(db);

        var results = await sut.SearchAsync("pho restaurant", "en", topK: 2, category: category);

        try
        {
            results.Should().HaveCount(2);
            results[0].Topic.Should().Be("Pho");
        }
        finally
        {
            await CleanupAsync(db, category);
        }
    }

    [Fact]
    public async Task SearchAsync_FiltersByLanguage()
    {
        // Seed a VI row and an EN row in the SAME category. Querying in 'vi'
        // must return only the VI row; querying in 'en' must return only the
        // EN row. Categories match, so the only differentiator is the
        // language filter — HanoiKnowledgeChunk.Category is the same on
        // both rows so we instead verify count + topic distinctness.
        var category = UniqueCategory("lang");

        await using var db = CreateDbContext();
        await SeedAsync(db,
            HanoiKnowledge.Create(category, "Pho-VI", "Phở nào ngon?", "Phở Thìn.", "vi", "pho,vi,Thìn"),
            HanoiKnowledge.Create(category, "Pho-EN", "Best pho?", "Pho Thìn.", "en", "pho,en,thìn"));
        var sut = new HanoiKnowledgeService(db);

        var viResults = await sut.SearchAsync("pho", "vi", category: category);
        var enResults = await sut.SearchAsync("pho", "en", category: category);

        try
        {
            viResults.Should().ContainSingle();
            viResults[0].Topic.Should().Be("Pho-VI");

            enResults.Should().ContainSingle();
            enResults[0].Topic.Should().Be("Pho-EN");
        }
        finally
        {
            await CleanupAsync(db, category);
        }
    }

    [Fact]
    public async Task SearchAsync_ReturnsEmpty_WhenNoMatch()
    {
        var category = UniqueCategory("nomatch");
        await using var db = CreateDbContext();
        await SeedAsync(db, HanoiKnowledge.Create(category, "Pho", "Pho?", "Yum.", "en"));
        var sut = new HanoiKnowledgeService(db);

        var results = await sut.SearchAsync("completely unrelated query xyz123", "en", category: category);

        try
        {
            results.Should().BeEmpty();
        }
        finally
        {
            await CleanupAsync(db, category);
        }
    }

    [Fact]
    public async Task SearchAsync_OnlyReturnsActiveEntries()
    {
        var category = UniqueCategory("active");
        await using var db = CreateDbContext();
        var inactive = HanoiKnowledge.Create(category, "Pho", "Q pho?", "A pho.", "en", "pho,active");
        inactive.Deactivate();
        await SeedAsync(db,
            inactive,
            HanoiKnowledge.Create(category, "Bun cha", "Q bun cha?", "A bun cha.", "en", "bun,cha,active"));
        var sut = new HanoiKnowledgeService(db);

        var results = await sut.SearchAsync("bun cha", "en", category: category);

        try
        {
            results.Should().ContainSingle();
            results[0].Topic.Should().Be("Bun cha");
        }
        finally
        {
            await CleanupAsync(db, category);
        }
    }

    [Fact]
    public async Task SearchAsync_HandlesNullCategory_AsNoFilter()
    {
        // V-32.29 regression: SearchAsync called with category=null (the default
        // from ChatPromptBuilder) MUST return matching rows across ALL categories.
        // Previously the code passed `category ?? ""` which became SQL `category = ''`,
        // matching nothing because no row has an empty category. The fix passes
        // DBNull.Value so the SQL `({1}::text IS NULL OR category = {1})` predicate
        // short-circuits to TRUE and the filter is bypassed.
        var catA = UniqueCategory("nullcat");
        var catB = UniqueCategory("nullcat2");
        await using var db = CreateDbContext();
        await SeedAsync(db,
            HanoiKnowledge.Create(catA, "Pho in A", "Q pho?", "A pho in category A.", "en", "pho,nullcatA"),
            HanoiKnowledge.Create(catB, "Pho in B", "Q pho?", "A pho in category B.", "en", "pho,nullcatB"));
        var sut = new HanoiKnowledgeService(db);

        // category=null must return BOTH rows (not filter them out).
        var results = await sut.SearchAsync("pho", "en", topK: 10, category: null);

        try
        {
            results.Should().HaveCount(2);
            results.Select(r => r.Category).Should().BeEquivalentTo(new[] { catA, catB });
        }
        finally
        {
            await CleanupAsync(db, catA);
            await CleanupAsync(db, catB);
        }
    }

    [Fact]
    public async Task SearchAsync_UnaccentInsensitive()
    {
        // "Hoàn Kiếm" (Vietnamese diacritics) should match a query typed without
        // diacritics thanks to f_unaccent_immutable in both the generated column
        // and the runtime tsquery.
        var category = UniqueCategory("unaccent");
        await using var db = CreateDbContext();
        await SeedAsync(db,
            HanoiKnowledge.Create(category, "Hoan Kiem Lake",
                "Tell me about Hoàn Kiếm Lake.",
                "Hoàn Kiếm Lake is in the Old Quarter.",
                "en"));
        var sut = new HanoiKnowledgeService(db);

        // Query uses no diacritics — unaccent must normalize on both sides.
        var results = await sut.SearchAsync("hoan kiem", "en", category: category);

        try
        {
            results.Should().NotBeEmpty();
            results[0].Topic.Should().Be("Hoan Kiem Lake");
        }
        finally
        {
            await CleanupAsync(db, category);
        }
    }

    [Fact]
    public async Task SearchAsync_EmptyQuery_ReturnsEmpty()
    {
        await using var db = CreateDbContext();
        var sut = new HanoiKnowledgeService(db);

        var results = await sut.SearchAsync("", "en");
        var whitespace = await sut.SearchAsync("   ", "vi");

        results.Should().BeEmpty();
        whitespace.Should().BeEmpty();
    }

    [Fact]
    public async Task SearchAsync_CategoryFilter()
    {
        var catA = UniqueCategory("a");
        var catB = UniqueCategory("b");
        await using var db = CreateDbContext();
        await SeedAsync(db,
            HanoiKnowledge.Create(catA, "Pho in A", "Q pho?", "A pho.", "en", "pho,catA"),
            HanoiKnowledge.Create(catB, "Pho in B", "Q pho?", "A pho.", "en", "pho,catB"));
        var sut = new HanoiKnowledgeService(db);

        var results = await sut.SearchAsync("pho", "en", topK: 10, category: catA);

        try
        {
            results.Should().ContainSingle();
            results[0].Category.Should().Be(catA);
        }
        finally
        {
            await CleanupAsync(db, catA);
            await CleanupAsync(db, catB);
        }
    }

    /// <summary>
    /// V-041: corpus đủ lớn (≥ 20 row) để IDF có ý nghĩa — 22 quán ăn cùng câu "mở cửa ... giá
    /// bình dân" (từ phổ biến) + 1 row Lăng Bác + 1 row Hồ Gươm (từ hiếm).
    /// </summary>
    private static async Task<string> SeedIdfCorpusAsync(ApplicationDbContext db, string category)
    {
        var rows = Enumerable.Range(1, 22).Select(i => HanoiKnowledge.Create(category, $"Quán {i}",
            $"Quán {i} ở đâu?", $"Quán {i} mở cửa từ 7 giờ sáng, giá bình dân, khi nào cũng đông.", "vi",
            $"quán {i}, mở cửa, giá bình dân")).ToList();
        rows.Add(HanoiKnowledge.Create(category, "Ho Chi Minh Mausoleum",
            "Lăng Chủ tịch Hồ Chí Minh được xây khi nào?", "Lăng khánh thành năm 1975 ở Ba Đình.", "vi",
            "Lăng Bác, Ba Đình, 1975"));
        rows.Add(HanoiKnowledge.Create(category, "Hoan Kiem Lake",
            "Hồ Hoàn Kiếm có truyền thuyết gì?", "Vua Lê Lợi trả gươm cho Rùa Vàng.", "vi",
            "Hồ Gươm, Rùa Vàng, Lê Lợi"));
        return await SeedAsync(db, rows.ToArray());
    }

    [Fact]
    public async Task SearchAsync_RareEntityOutranksCommonWords()
    {
        // V-041: "mở/cửa/khi" có ở 22/24 row ⇒ IDF thấp; "Lăng Bác" chỉ ở 1 row ⇒ phải đứng đầu.
        var category = UniqueCategory("idf_rare");
        await using var db = CreateDbContext();
        await SeedIdfCorpusAsync(db, category);
        var sut = new HanoiKnowledgeService(db);

        var results = await sut.SearchAsync("Lăng Bác mở cửa khi nào?", "vi", category: category);

        try
        {
            results.Should().NotBeEmpty();
            results[0].Topic.Should().Be("Ho Chi Minh Mausoleum");
        }
        finally
        {
            await CleanupAsync(db, category);
        }
    }

    [Fact]
    public async Task SearchAsync_FillerWordsDoNotHideMatch()
    {
        // V-041: trước đây "kể chuyện ... ngắn gọn thôi" pha loãng ts_rank xuống dưới ngưỡng ⇒ 0 row.
        var category = UniqueCategory("idf_filler");
        await using var db = CreateDbContext();
        await SeedIdfCorpusAsync(db, category);
        var sut = new HanoiKnowledgeService(db);

        var results = await sut.SearchAsync("Kể chuyện hồ Gươm ngắn gọn thôi", "vi", category: category);

        try
        {
            results.Should().NotBeEmpty();
            results[0].Topic.Should().Be("Hoan Kiem Lake");
        }
        finally
        {
            await CleanupAsync(db, category);
        }
    }

    [Fact]
    public async Task SearchAsync_StoryWords_DoNotPullOtherLegends()
    {
        // "sự tích" hiếm ⇒ idf cao; bài mẫu "Kể sự tích Chùa Một Cột" từng đứng trên Hồ Gươm, đẩy Hồ Gươm khỏi top 3.
        var category = UniqueCategory("idf_story");
        await using var db = CreateDbContext();
        await SeedIdfCorpusAsync(db, category);
        await SeedAsync(db,
            HanoiKnowledge.Create(category, "One Pillar Pagoda", "Kể sự tích Chùa Một Cột", "Vua Lý Thái Tông mộng thấy Quan Âm.", "vi", "Chùa Một Cột, sự tích"),
            HanoiKnowledge.Create(category, "Bach Ma Temple", "Kể sự tích đền Bạch Mã", "Ngựa trắng chỉ đường đắp thành.", "vi", "Đền Bạch Mã, sự tích"));
        var sut = new HanoiKnowledgeService(db);

        var results = await sut.SearchAsync("Kể cho mình nghe sự tích Hồ Gươm", "vi", category: category);

        try
        {
            results.Should().NotBeEmpty();
            results[0].Topic.Should().Be("Hoan Kiem Lake");
            results.Select(r => r.Topic).Should().NotContain(new[] { "One Pillar Pagoda", "Bach Ma Temple" });
        }
        finally
        {
            await CleanupAsync(db, category);
        }
    }

    [Fact]
    public async Task SearchAsync_OnlyCommonWordsMatched_ReturnsEmpty()
    {
        // V-041: câu ngoài phạm vi chỉ trùng từ phổ biến ("giá") ⇒ không trả chunk rác.
        var category = UniqueCategory("idf_common");
        await using var db = CreateDbContext();
        await SeedIdfCorpusAsync(db, category);
        var sut = new HanoiKnowledgeService(db);

        var results = await sut.SearchAsync("Giá xăng hôm nay thế nào?", "vi", category: category);

        try
        {
            results.Should().BeEmpty();
        }
        finally
        {
            await CleanupAsync(db, category);
        }
    }

    // Hôm nay giờ VN; mốc lệch ±2 ngày để test không chập chờn quanh nửa đêm.
    private static DateOnly VnToday => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));

    private static HanoiKnowledge Event(string category, string topic, string question, string keywords,
        DateOnly startsOn, DateOnly endsOn, string language = "vi")
    {
        var e = HanoiKnowledge.Create(category, topic, question, $"{topic}. Thời gian: {startsOn:dd/MM} - {endsOn:dd/MM/yyyy}.", language, keywords);
        e.SetSchedule(startsOn, endsOn);
        return e;
    }

    [Fact]
    public async Task SearchAsync_EndedEvent_IsExcluded()
    {
        var category = UniqueCategory("event_ended");
        await using var db = CreateDbContext();
        await SeedAsync(db,
            Event(category, "Old exhibition", "Triển lãm tranh lụa", "triển lãm, tranh lụa", VnToday.AddDays(-30), VnToday.AddDays(-2)),
            Event(category, "Current exhibition", "Triển lãm tranh lụa", "triển lãm, tranh lụa", VnToday.AddDays(-30), VnToday.AddDays(2)));
        var sut = new HanoiKnowledgeService(db);

        var results = await sut.SearchAsync("triển lãm tranh lụa", "vi", category: category);

        try
        {
            results.Select(r => r.Topic).Should().Equal("Current exhibition");
            results[0].EndsOn.Should().Be(VnToday.AddDays(2));
        }
        finally
        {
            await CleanupAsync(db, category);
        }
    }

    [Theory]
    [InlineData("Văn Miếu Quốc Tử Giám có gì?", "Temple of Literature")]
    [InlineData("Triển lãm ở Văn Miếu Quốc Tử Giám", "Imperial Academy exhibition")]
    public async Task SearchAsync_EventRankedBelowPlace_UnlessAskingForEvents(string query, string expectedFirst)
    {
        // Bài sự kiện nhắc tên di tích không được chiếm chỗ bài về di tích khi khách không hỏi sự kiện.
        // Giảm điểm theo category 'event' thật ⇒ tìm không lọc category; topic có tiền tố riêng để dọn.
        var prefix = $"test_{Guid.NewGuid():N}_";
        await using var db = CreateDbContext();
        // Bài sự kiện nhắc tên nhiều hơn ⇒ ts_rank (tiebreak) nghiêng về nó; chỉ hệ số giảm điểm mới đẩy nó xuống.
        var exhibition = HanoiKnowledge.Create("event", prefix + "Imperial Academy exhibition", "Triển lãm ở Văn Miếu – Quốc Tử Giám",
            "Triển lãm Quốc Tử Giám Thăng Long tại Văn Miếu – Quốc Tử Giám, kỷ niệm 950 năm Văn Miếu – Quốc Tử Giám.",
            "vi", "Văn Miếu, Quốc Tử Giám, triển lãm");
        exhibition.SetSchedule(VnToday.AddDays(-5), VnToday.AddDays(30));
        db.HanoiKnowledges.AddRange(
            HanoiKnowledge.Create(UniqueCategory("history"), prefix + "Temple of Literature", "Văn Miếu – Quốc Tử Giám có gì?",
                "Trường đại học đầu tiên của Việt Nam.", "vi", "Văn Miếu, Quốc Tử Giám"),
            exhibition);
        await db.SaveChangesAsync();
        var sut = new HanoiKnowledgeService(db);

        var results = await sut.SearchAsync(query, "vi");

        try
        {
            var mine = results.Where(r => r.Topic.StartsWith(prefix)).Select(r => r.Topic[prefix.Length..]).ToList();
            mine.Should().HaveCount(2);
            mine[0].Should().Be(expectedFirst);
        }
        finally
        {
            db.HanoiKnowledges.RemoveRange(await db.HanoiKnowledges.Where(k => k.Topic.StartsWith(prefix)).ToListAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task GetEventsAsync_ReturnsEventsOverlappingWindow_SoonestAndShortestFirst()
    {
        var prefix = $"test_{Guid.NewGuid():N}_";
        var today = VnToday;
        await using var db = CreateDbContext();
        db.HanoiKnowledges.AddRange(
            Event("event", prefix + "ended", "Q", "k", today.AddDays(-40), today.AddDays(-1)),
            Event("event", prefix + "runs all year", "Q", "k", today.AddDays(-100), today.AddDays(200)),
            Event("event", prefix + "starts in 3 days", "Q", "k", today.AddDays(3), today.AddDays(5)),
            Event("event", prefix + "today only", "Q", "k", today, today),
            Event("event", prefix + "after window", "Q", "k", today.AddDays(20), today.AddDays(25)),
            Event("event", prefix + "english", "Q", "k", today, today, language: "en"));
        await db.SaveChangesAsync();
        var sut = new HanoiKnowledgeService(db);

        var results = await sut.GetEventsAsync("vi", today, today.AddDays(14), max: 10);

        try
        {
            results.Select(r => r.Topic).Where(t => t.StartsWith(prefix)).Select(t => t[prefix.Length..])
                .Should().Equal("today only", "runs all year", "starts in 3 days");
        }
        finally
        {
            var rows = await db.HanoiKnowledges.Where(k => k.Topic.StartsWith(prefix)).ToListAsync();
            db.HanoiKnowledges.RemoveRange(rows);
            await db.SaveChangesAsync();
        }
    }

    private static async Task CleanupAsync(ApplicationDbContext db, string category)
    {
        // Best-effort cleanup; tests share a database so each fixture isolates
        // itself via its unique category. We delete by category to keep the
        // delete simple and idempotent.
        var rows = await db.HanoiKnowledges
            .Where(k => k.Category == category)
            .ToListAsync();
        db.HanoiKnowledges.RemoveRange(rows);
        await db.SaveChangesAsync();
    }
}
