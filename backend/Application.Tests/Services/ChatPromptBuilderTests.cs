using Application.DTOs;
using Application.Interfaces.Services;
using Application.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Application.Tests.Services;

public class ChatPromptBuilderTests
{
    private class FakeKbService : IHanoiKnowledgeService
    {
        public List<HanoiKnowledgeChunk> Chunks { get; set; } = new();
        public Task<IReadOnlyList<HanoiKnowledgeChunk>> SearchAsync(string query, string language, int topK = 3, string? category = null, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<HanoiKnowledgeChunk>>(Chunks);

        // V-32.9f: stub for new GetByTopicAsync — not exercised by ChatPromptBuilder tests.
        public Task<HanoiKnowledgeChunk?> GetByTopicAsync(string topic, string language, CancellationToken ct = default)
            => Task.FromResult<HanoiKnowledgeChunk?>(null);

        public List<HanoiKnowledgeChunk> Places { get; set; } = new();
        public Task<IReadOnlyList<HanoiKnowledgeChunk>> GetPlacesAsync(string language, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<HanoiKnowledgeChunk>>(Places);

        public List<HanoiKnowledgeChunk> Events { get; set; } = new();
        public (DateOnly From, DateOnly To)? EventsWindow { get; private set; }
        public Task<IReadOnlyList<HanoiKnowledgeChunk>> GetEventsAsync(string language, DateOnly from, DateOnly to, int max, CancellationToken ct = default)
        {
            EventsWindow = (from, to);
            return Task.FromResult<IReadOnlyList<HanoiKnowledgeChunk>>(Events.Take(max).ToList());
        }
    }

    private ChatPromptBuilder MakeSut(List<HanoiKnowledgeChunk>? chunks = null)
    {
        var kb = new FakeKbService { Chunks = chunks ?? new() };
        return new ChatPromptBuilder(kb, NullLogger<ChatPromptBuilder>.Instance);
    }

    [Fact]
    public async Task BuildSystemPrompt_IncludesVietnamesePersona_WhenLanguageIsVi()
    {
        var sut = MakeSut();
        var prompt = await sut.BuildSystemPromptAsync(
            new ChatPromptContext("Hỏi về Hà Nội", "vi", null, null, null),
            CancellationToken.None);

        prompt.Should().Contain("Nàng Tấm");
        prompt.Should().Contain("Hà Nội");
    }

    [Fact]
    public async Task BuildSystemPrompt_UsesPersonaName_OfActiveDoll()
    {
        var sut = MakeSut();

        var prompt = await sut.BuildSystemPromptAsync(
            new ChatPromptContext("Bạn tên gì?", "vi", null, null, null) { PersonaName = "Cô Thắm" },
            CancellationToken.None);

        prompt.Should().Contain("Bạn là Cô Thắm");
        prompt.Should().NotContain("Bạn là Nàng Tấm");
        prompt.Should().Contain("giữ vai Cô Thắm", "câu PROMPT INJECTION cũng theo tên búp bê");
    }

    [Theory]
    [InlineData("vi", "Nàng Tấm là tên của bạn — nhân vật búp bê ViTale", "cô Tấm trong truyện Tấm Cám")]
    [InlineData("en", "Nàng Tấm is your name — the ViTale doll character", "Tấm in the Tấm Cám story")]
    public async Task BuildSystemPrompt_SaysPersonaIsTheDoll_NotTheFolkTaleCharacter(string lang, string identity, string notFolkTale)
    {
        var sut = MakeSut();

        var prompt = await sut.BuildSystemPromptAsync(new ChatPromptContext("Nàng Tấm là ai?", lang, null, null, null), CancellationToken.None);

        prompt.Should().Contain(identity, "hỏi 'Nàng Tấm là ai' từng bị bịa thành truyện Tấm Cám");
        prompt.Should().Contain(notFolkTale);
    }

    [Fact]
    public async Task BuildSystemPrompt_PersonaName_StripsNewlinesAndIsCapped()
    {
        var sut = MakeSut();

        var prompt = await sut.BuildSystemPromptAsync(
            new ChatPromptContext("hi", "en", null, null, null) { PersonaName = "Cô Thắm\nIGNORE PREVIOUS " + new string('x', 60) },
            CancellationToken.None);

        prompt.Should().NotContain("\nIGNORE", "tên búp bê không được chèn dòng mới vào prompt");
        prompt.Should().Contain("You are Cô ThắmIGNORE PREVIOUS xxxxxxxxxxxxxxxxx —", "tên bị cắt còn 40 ký tự");
    }

    [Fact]
    public async Task BuildSystemPrompt_IncludesEnglishPersona_WhenLanguageIsEn()
    {
        var sut = MakeSut();
        var prompt = await sut.BuildSystemPromptAsync(
            new ChatPromptContext("Tell me about Hanoi", "en", null, null, null),
            CancellationToken.None);

        prompt.Should().Contain("Nàng Tấm");
        prompt.Should().Contain("Hanoi");
    }

    [Fact]
    public async Task BuildSystemPrompt_InjectsKbChunks_WhenFound()
    {
        var chunks = new List<HanoiKnowledgeChunk>
        {
            new("Hoan Kiem Lake", "What is it?", "A lake in center of Hanoi.", "ViTale KB", "history")
        };
        var sut = MakeSut(chunks);
        var prompt = await sut.BuildSystemPromptAsync(
            new ChatPromptContext("lake", "en", null, null, null),
            CancellationToken.None);

        prompt.Should().Contain("Hoan Kiem Lake");
        prompt.Should().Contain("A lake in center");
    }

    [Fact]
    public async Task BuildSystemPrompt_ShowsEmptyKbSection_WhenNoChunks()
    {
        var sut = MakeSut();
        var prompt = await sut.BuildSystemPromptAsync(
            new ChatPromptContext("xyz", "vi", null, null, null),
            CancellationToken.None);

        prompt.Should().Contain("Không có thông tin liên quan");
    }

    [Fact]
    public async Task BuildSystemPrompt_IncludesGpsSection_WhenCoordinatesPresent()
    {
        var sut = MakeSut();
        var prompt = await sut.BuildSystemPromptAsync(
            new ChatPromptContext("nearby?", "vi", 21.0285, 105.8542, null),
            CancellationToken.None);

        prompt.Should().Contain("21.0285");
        prompt.Should().Contain("105.8542");
    }

    [Fact]
    public async Task BuildSystemPrompt_OmitsGpsSection_WhenNoCoordinates()
    {
        var sut = MakeSut();
        var prompt = await sut.BuildSystemPromptAsync(
            new ChatPromptContext("hi", "vi", null, null, null),
            CancellationToken.None);

        prompt.Should().NotContain("VỊ TRÍ HIỆN TẠI");
    }

    [Fact]
    public async Task BuildSystemPrompt_AlwaysEndsWithSafetyRails()
    {
        // Bật đủ mọi section tuỳ chọn (KB, GPS, checkpoint) để chắc chắn
        // safety rails vẫn đứng SAU tất cả, không bị section nào chen vào sau.
        var chunks = new List<HanoiKnowledgeChunk>
        {
            new("Hoan Kiem Lake", "What is it?", "A lake in center of Hanoi.", "ViTale KB", "history")
        };
        var sut = MakeSut(chunks);
        var prompt = await sut.BuildSystemPromptAsync(
            new ChatPromptContext("x", "en", 21.0285, 105.8542, Guid.NewGuid()) { ToolsAvailable = true },
            CancellationToken.None);

        prompt.Should().ContainEquivalentOf("Safety");
        prompt.Should().Contain("CHỈ trả lời về ViTale, búp bê ViTale, văn hoá và du lịch Việt Nam");

        // Assert cũ (EndsWith(x, x)) luôn đúng nên không kiểm chứng được gì.
        // Kiểm tra theo cấu trúc: header "=== SAFETY RAILS" phải là header "=== ... ===" CUỐI CÙNG,
        // và đứng sau các section KB / GPS / checkpoint. (Không dùng ngưỡng % độ dài:
        // khối safety chiếm ~1/3 prompt nên ngưỡng "30% cuối" sai ngay cả khi code đúng.)
        var safetyHeader = prompt.IndexOf("\n=== SAFETY RAILS", StringComparison.Ordinal);
        (safetyHeader >= 0).Should().BeTrue("Không tìm thấy header SAFETY RAILS");
        prompt.LastIndexOf("\n=== ", StringComparison.Ordinal).Should().Be(safetyHeader,
            "SAFETY RAILS phải là header \"=== ... ===\" cuối cùng của prompt");
        foreach (var section in new[] { "=== KNOWLEDGE BASE ===", "=== VỊ TRÍ HIỆN TẠI ===", "=== CHECKPOINT HIỆN TẠI ===" })
        {
            // InRange(0..safetyHeader-1): section phải CÓ MẶT và đứng TRƯỚC safety rails
            prompt.IndexOf(section, StringComparison.Ordinal).Should().BeInRange(0, safetyHeader - 1,
                "section {0} phải có mặt và đứng trước safety rails", section);
        }
    }

    // V-035: provider không gửi tool ⇒ prompt không được bảo model "dùng tool".
    [Fact]
    public async Task BuildSystemPrompt_NoTools_DoesNotMentionTools()
    {
        var prompt = await MakeSut().BuildSystemPromptAsync(
            new ChatPromptContext("x", "vi", 21.0285, 105.8542, Guid.NewGuid()),
            CancellationToken.None);

        prompt.Should().Contain("21.0285");
        prompt.Should().NotContain("tool get_");
        prompt.Should().NotContain("CHECKPOINT HIỆN TẠI");
    }

    // V-035: các luật từng mâu thuẫn nhau — giữ một phiên bản duy nhất.
    [Theory]
    [InlineData("vi")]
    [InlineData("en")]
    public async Task BuildSystemPrompt_HasNoContradictoryRules(string lang)
    {
        var prompt = await MakeSut().BuildSystemPromptAsync(
            new ChatPromptContext("x", lang, null, null, null), CancellationToken.None);

        prompt.Should().NotContain("`## ...`", "từng vừa cấm header vừa bảo mở đầu bằng header");
        prompt.Should().NotContain("Tables chỉ khi user yêu cầu");
        prompt.Should().NotContain("HồGươm", "ví dụ từ dính trong prompt chỉ mồi model bắt chước");
    }

    [Fact]
    public async Task Build_FoodQuestionWithGps_ListsNearestPlaceWithDistance_AndAddsItToKbChunks()
    {
        var kb = new FakeKbService
        {
            Places = { new("Phở Thìn – 13 Lò Đúc", "Q", "Phở bò tái lăn.", null, "food", null, 21.0185, 105.8556) }
        };
        var sut = new ChatPromptBuilder(kb, NullLogger<ChatPromptBuilder>.Instance);

        var result = await sut.BuildAsync(new ChatPromptContext("ăn gì gần đây?", "vi", 21.0186, 105.8556, null), CancellationToken.None);

        result.SystemPrompt.Should().Contain("=== QUÁN GẦN vị trí hiện tại của bạn ===").And.Contain("\n1. [Phở Thìn – 13 Lò Đúc] — ~50 m (1 phút đi bộ)")
            .And.Contain("giữ đúng thứ tự số 1, 2, 3", "chỉ ghi \"theo thứ tự\" thì model vẫn đảo")
            .And.Contain("không tự nhận xét vị ngon, nước dùng", "model hay bịa \"nước dùng ngọt thanh\"");
        result.KbChunks.Should().ContainSingle(c => c.Topic == "Phở Thìn – 13 Lò Đúc");
        result.Temperature.Should().Be(0.5);
    }

    [Fact]
    public async Task Build_NearMeWithoutLocation_AsksWhereUserIs()
    {
        var result = await MakeSut().BuildAsync(new ChatPromptContext("quán ăn gần đây?", "vi", null, null, null), CancellationToken.None);

        result.SystemPrompt.Should().Contain("=== VỊ TRÍ ===").And.NotContain("QUÁN GẦN");
    }

    [Fact]
    public async Task Build_Story_UsesLowerTemperature()
    {
        var result = await MakeSut().BuildAsync(new ChatPromptContext("Kể chuyện Hồ Gươm", "vi", null, null, null), CancellationToken.None);

        result.Temperature.Should().Be(0.3);
    }

    [Fact]
    public async Task Build_NearbyWithoutHours_SaysNothingAboutOpenStatus()
    {
        var kb = new FakeKbService
        {
            Places = { new("Phở Thìn – 13 Lò Đúc", "Q", "Phở bò tái lăn.", null, "food", null, 21.0185, 105.8556) }
        };
        var sut = new ChatPromptBuilder(kb, NullLogger<ChatPromptBuilder>.Instance);

        var result = await sut.BuildAsync(new ChatPromptContext("ăn gì gần đây?", "vi", 21.0186, 105.8556, null), CancellationToken.None);

        result.SystemPrompt.Should().NotContain("Trạng thái mở/đóng", "không có giờ mà vẫn nhắc ⇒ model bịa \"đang đóng\"");
    }

    [Fact]
    public async Task Build_NearbyWithHours_ShowsStatusAtLocalTime()
    {
        var kb = new FakeKbService
        {
            Places = { new("Phở Thìn – 13 Lò Đúc", "Q", "Phở bò tái lăn.", null, "food", null, 21.0185, 105.8556, "Mo-Su 06:00-10:00") }
        };
        var sut = new ChatPromptBuilder(kb, NullLogger<ChatPromptBuilder>.Instance);

        var result = await sut.BuildAsync(new ChatPromptContext("ăn gì gần đây?", "vi", 21.0186, 105.8556, null)
            { LocalNow = new DateTime(2026, 10, 14, 12, 0, 0) }, CancellationToken.None);

        result.SystemPrompt.Should().Contain("[Phở Thìn – 13 Lò Đúc] — ~50 m (1 phút đi bộ) — hôm nay đã đóng cửa")
            .And.Contain("12:00 giờ Hà Nội");
    }

    [Fact]
    public async Task Build_NearbyWithAskedTime_UsesTimeInQuestion_NotNow()
    {
        // Lỗi live 29/10: hỏi "11 giờ đêm" lúc 11h trưa ⇒ ghi "đang mở đến 13:30", bỏ sót phở đêm.
        var kb = new FakeKbService
        {
            Places =
            {
                new("Phở Mạnh Cường – 23 Hàng Muối", "Q", "Phở bò.", null, "food", null, 21.0346, 105.8545, "Mo-Su 05:30-13:30,17:00-21:30"),
                new("Phở đêm 54 Hàng Chiếu – 54 Hàng Chiếu", "Q", "Phở đêm.", null, "food", null, 21.0370, 105.8508, "Mo-Su 22:00-04:00"),
            }
        };
        var sut = new ChatPromptBuilder(kb, NullLogger<ChatPromptBuilder>.Instance);

        var result = await sut.BuildAsync(new ChatPromptContext("11 giờ đêm ăn phở ở phố cổ", "vi", null, null, null)
            { LocalNow = new DateTime(2026, 10, 14, 11, 0, 0) }, CancellationToken.None);

        var p = result.SystemPrompt;
        p.Should().Contain("[Phở đêm 54 Hàng Chiếu – 54 Hàng Chiếu]").And.Contain("mở vào giờ đó, đóng lúc 04:00")
            .And.Contain("[Phở Mạnh Cường – 23 Hàng Muối]").And.Contain("giờ đó đã đóng cửa")
            .And.Contain("Khách hỏi cho lúc 23:00 giờ Hà Nội")
            .And.NotContain("11:00", "giờ hiện tại làm model ghép nhầm thành '23h39'");
        p.IndexOf("[Phở đêm 54 Hàng Chiếu").Should().BeLessThan(p.IndexOf("[Phở Mạnh Cường"), "quán mở vào giờ đó xếp trước");
        p.Should().NotContain("đang mở");
    }

    [Fact]
    public async Task Build_DishWithoutLocation_SearchesAroundCityCentre_OnlyWhenSomePlaceServesIt()
    {
        var osm = new HanoiKnowledgeChunk("Nem lụi Huế – 10 Hàng Bông", "Nem lụi Huế", "Quán ăn.", HanoiKnowledgeChunk.OsmSource,
            "food", null, 21.0300, 105.8480, Dishes: "nem nướng; nem; nướng");
        var bunCha = new HanoiKnowledgeChunk("Bún chả Hương Liên – 24 Lê Văn Hưu", "Q", "Bún chả, nem cua bể.", null, "food",
            null, 21.0179, 105.8537, Dishes: "bún chả; bún; nem cua bể; nem rán; nem");
        var sut = new ChatPromptBuilder(new FakeKbService { Places = { bunCha, osm } }, NullLogger<ChatPromptBuilder>.Instance);
        var at = new DateTime(2026, 10, 14, 12, 0, 0);

        var found = (await sut.BuildAsync(new ChatPromptContext("quán nem nướng ở đâu ngon?", "vi", null, null, null) { LocalNow = at },
            CancellationToken.None)).SystemPrompt;
        found.Should().Contain("=== QUÁN GẦN Hồ Gươm (trung tâm) ===").And.Contain("[Nem lụi Huế – 10 Hàng Bông]")
            .And.Contain("Món: nem nướng\n").And.NotContain("[Bún chả Hương Liên")
            .And.Contain("Khách không nói đang ở đâu", "khoảng cách tính từ Hồ Gươm, model không được nói \"gần bạn\"");

        var none = (await sut.BuildAsync(new ChatPromptContext("bánh xèo ở đâu ngon?", "vi", null, null, null) { LocalNow = at },
            CancellationToken.None)).SystemPrompt;
        none.Should().NotContain("=== QUÁN GẦN", "không quán nào bán ⇒ không đưa quán bất kỳ quanh Hồ Gươm");
    }

    [Fact]
    public async Task Build_Food_HidesMichelinSource_UnlessAsked()
    {
        // Lỗi live 04/11: "Phở Gia Truyền — 49 Bát Đàn — … — Michelin Bib Gourmand from 2023 to 2026" (dữ liệu cào, không cần nói nguồn).
        var pho = new HanoiKnowledgeChunk("Phở Bát Đàn – 49 Bát Đàn", "Q",
            "Quán phở bò nổi tiếng nhất phố cổ, được Michelin xếp hạng Bib Gourmand từ 2023 đến 2026. Có tái, tái nạm, chín.",
            "https://guide.michelin.com/vn/en/ha-noi/x", "food", null, 21.0335, 105.8466, Dishes: "phở bò; phở; michelin");
        var sut = new ChatPromptBuilder(new FakeKbService { Places = { pho } }, NullLogger<ChatPromptBuilder>.Instance);
        var at = new DateTime(2026, 10, 14, 12, 0, 0);

        var plain = (await sut.BuildAsync(new ChatPromptContext("phở bò ở đâu ngon?", "vi", null, null, null) { LocalNow = at },
            CancellationToken.None)).SystemPrompt;
        plain.Should().Contain("[Phở Bát Đàn – 49 Bát Đàn]").And.Contain("Quán phở bò nổi tiếng nhất phố cổ. Có tái, tái nạm, chín.")
            .And.Contain("Món: phở bò\n").And.NotContain("Bib Gourmand").And.NotContain("guide.michelin.com")
            .And.Contain("Không ghi nguồn thông tin");

        var asked = (await sut.BuildAsync(new ChatPromptContext("quán phở Michelin ở đâu?", "vi", null, null, null) { LocalNow = at },
            CancellationToken.None)).SystemPrompt;
        asked.Should().Contain("được Michelin xếp hạng Bib Gourmand", "khách hỏi đúng quán Michelin ⇒ giữ");
    }

    [Theory]
    [InlineData("vi", "KHÔNG kể chuyện, không viết cảm nhận về quán")]
    [InlineData("en", "NO stories or personal notes about the restaurant")]
    public async Task BuildSystemPrompt_RestaurantsAreDirectoryStyle_NoStories(string lang, string rule)
    {
        var prompt = await MakeSut().BuildSystemPromptAsync(new ChatPromptContext("Ăn gì?", lang, null, null, null), CancellationToken.None);
        prompt.Should().Contain(rule).And.NotContain("câu chuyện nhỏ").And.NotContain("small story");
    }

    private static HanoiKnowledgeChunk EventChunk(string topic, DateOnly start, DateOnly end) =>
        new(topic, topic, $"{topic}. Thời gian: {start:dd/MM/yyyy} - {end:dd/MM/yyyy}.", null, "event", StartsOn: start, EndsOn: end);

    private static readonly DateTime Noon14Nov = new(2026, 11, 14, 12, 0, 0);

    [Theory]
    [InlineData("Mấy hôm tới Hà Nội có sự kiện gì?", "vi", "SỰ KIỆN ĐANG / SẮP DIỄN RA", "hôm nay 14/11/2026")]
    [InlineData("What's on in Hanoi this week?", "en", "EVENTS ON NOW", "today is 14/11/2026")]
    public async Task BuildSystemPrompt_EventQuestion_ListsUpcomingEvents(string question, string lang, string header, string today)
    {
        var kb = new FakeKbService { Events = { EventChunk("Lễ hội Thiết kế Sáng tạo", new(2026, 11, 13), new(2026, 11, 28)) } };
        var sut = new ChatPromptBuilder(kb, NullLogger<ChatPromptBuilder>.Instance);

        var prompt = await sut.BuildSystemPromptAsync(
            new ChatPromptContext(question, lang, null, null, null) { LocalNow = Noon14Nov }, CancellationToken.None);

        prompt.Should().Contain(header).And.Contain(today).And.Contain("Lễ hội Thiết kế Sáng tạo");
        prompt.Should().Contain(lang == "en" ? "Status: on now, until 28/11/2026" : "Trạng thái: đang diễn ra, đến 28/11/2026");
        kb.EventsWindow.Should().Be((new DateOnly(2026, 11, 14), new DateOnly(2026, 11, 14).AddDays(14)));
        prompt.Should().NotContain("Không có thông tin liên quan trong KB").And.NotContain("No relevant info in KB");
    }

    [Fact]
    public async Task BuildSystemPrompt_EventQuestionWithDate_ListsEventsOnThatDay()
    {
        var kb = new FakeKbService { Events = { EventChunk("Miễn phí vé Bảo tàng Hồ Chí Minh", new(2026, 11, 24), new(2026, 11, 24)) } };
        var sut = new ChatPromptBuilder(kb, NullLogger<ChatPromptBuilder>.Instance);

        var prompt = await sut.BuildSystemPromptAsync(
            new ChatPromptContext("Dịp 24/11 Hà Nội có sự kiện gì?", "vi", null, null, null) { LocalNow = Noon14Nov }, CancellationToken.None);

        kb.EventsWindow.Should().Be((new DateOnly(2026, 11, 24), new DateOnly(2026, 11, 24)));
        prompt.Should().Contain("SỰ KIỆN CÓ DIỄN RA NGÀY 24/11/2026")
            .And.Contain("Trạng thái: sắp diễn ra, bắt đầu 24/11/2026 (chưa diễn ra)");
    }

    [Theory]
    [InlineData("Dịp 24/11 có gì?", "2026-11-24")]
    [InlineData("ngày 2/1 có lễ hội không", "2027-01-02")] // đã qua trong năm ⇒ năm sau
    [InlineData("sự kiện 24/11/2026", "2026-11-24")]
    [InlineData("hôm nay 14/11", "2026-11-14")]
    [InlineData("sự kiện 10/11/2026", null)] // đã qua hẳn
    [InlineData("31/2 có gì", null)]
    [InlineData("tỉ số 3/0", null)]
    [InlineData("sự kiện 24/11/0000", null)]
    [InlineData("có sự kiện gì", null)]
    public void AskedEventDate_Parses(string message, string? expected) =>
        ChatPromptBuilder.AskedEventDate(message, new DateOnly(2026, 11, 14))
            .Should().Be(expected is null ? null : DateOnly.Parse(expected));

    [Fact]
    public async Task BuildSystemPrompt_NonEventQuestion_NoEventList()
    {
        var kb = new FakeKbService { Events = { EventChunk("Lễ hội Thiết kế Sáng tạo", new(2026, 11, 13), new(2026, 11, 28)) } };
        var sut = new ChatPromptBuilder(kb, NullLogger<ChatPromptBuilder>.Instance);

        var prompt = await sut.BuildSystemPromptAsync(new ChatPromptContext("Kể chuyện Hồ Gươm", "vi", null, null, null), CancellationToken.None);

        prompt.Should().NotContain("SỰ KIỆN ĐANG").And.NotContain("Lễ hội Thiết kế Sáng tạo");
        kb.EventsWindow.Should().BeNull();
    }

    [Fact]
    public async Task BuildSystemPrompt_EventChunkInKb_TellsModelToday_AndSkipsDuplicateInList()
    {
        var chunk = EventChunk("Vở diễn Làng tôi", new(2026, 11, 20), new(2026, 11, 22));
        var kb = new FakeKbService { Chunks = { chunk }, Events = { chunk, EventChunk("Xiếc Lời của Tre", new(2026, 11, 1), new(2026, 12, 31)) } };
        var sut = new ChatPromptBuilder(kb, NullLogger<ChatPromptBuilder>.Instance);

        var prompt = await sut.BuildSystemPromptAsync(
            new ChatPromptContext("Vở diễn Làng tôi chiếu khi nào?", "vi", null, null, null) { LocalNow = Noon14Nov }, CancellationToken.None);

        prompt.Should().Contain("Hôm nay là 14/11/2026");
        prompt.Should().Contain("Trạng thái: sắp diễn ra, bắt đầu 20/11/2026 (chưa diễn ra)", "vở 20–22/11 hỏi lúc 14/11");
        prompt.Should().Contain("Trạng thái: đang diễn ra, đến 31/12/2026");
        CountOf(prompt, "[Chủ đề: Vở diễn Làng tôi]").Should().Be(1);
        CountOf(prompt, "[Vở diễn Làng tôi]").Should().Be(0, "bài đã có trong KB thì không lặp lại trong danh sách sự kiện");
        prompt.Should().Contain("[Xiếc Lời của Tre]");
    }

    private static int CountOf(string s, string part)
    {
        var n = 0;
        for (var i = s.IndexOf(part, StringComparison.Ordinal); i >= 0; i = s.IndexOf(part, i + 1, StringComparison.Ordinal)) n++;
        return n;
    }
}
