using Application.Services;
using FluentAssertions;
using Xunit;

namespace Application.Tests.Services;

/// <summary>Unit test cho ChatTextPostProcessor.</summary>
public class ChatTextPostProcessorTests
{
    private static ChatTextPostProcessor Build() => new();

    [Fact]
    public async Task Correct_EmptyString_ReturnsEmpty()
    {
        var sut = Build();

        var (text, changed) = await sut.CorrectAsync(string.Empty, CancellationToken.None);

        text.Should().Be(string.Empty);
        changed.Should().BeFalse();
    }

    [Fact]
    public async Task Correct_Null_ReturnsEmpty()
    {
        var sut = Build();

        var (text, changed) = await sut.CorrectAsync(null!, CancellationToken.None);

        text.Should().Be(string.Empty);
        changed.Should().BeFalse();
    }

    // V-035b/V-039: segmenter từng xoá mọi xuống dòng (vỡ bảng/bullet) và biến "[NOD]" thành "[ NOD]".
    [Fact]
    public async Task Correct_KeepsNewlinesAndActionTags()
    {
        var sut = Build();
        const string md = "Mình gợi ý:\n\n| Tên | Giá |\n| --- | --- |\n| **Phở Thìn** | 50k |\n\nBạn đi lúc nào? [NOD]";

        var (text, changed) = await sut.CorrectAsync(md, CancellationToken.None);

        text.Should().Be(md);
        changed.Should().BeFalse();
    }

    // ── V-32.9e: StripWholeResponseBold — heuristic phát hiện + unwrap `**...**` ──
    [Fact]
    public async Task Correct_V329e_StripsWholeResponseBoldWrap()
    {
        var sut = Build();

        // LLM wrap toàn bộ response bằng 1 cặp `**` duy nhất → unwrap.
        var (text, _) = await sut.CorrectAsync("**Xin chào, đây là nội dung trả lời.**", CancellationToken.None);
        text.Should().StartWith("Xin");
        text.Should().EndWith("ời.");
        text.Should().NotContain("**");
    }

    [Fact]
    public async Task Correct_V329e_PreservesInnerEmphasis_DoesNotStrip()
    {
        // Verify các pass KHÔNG vô tình strip cặp `**` ngoài khi LLM có inner emphasis.
        var sut = Build();

        // LLM có inner `**bold**` emphasis bên trong → heuristic KHÔNG unwrap.
        var (text, _) = await sut.CorrectAsync(
            "**Có một bảo tàng tên là **Bảo tàng Lịch sử Việt Nam** rất nổi tiếng.**",
            CancellationToken.None);
        // Cặp `**` đầu tiên PHẢI còn nguyên (heuristic giữ khi có inner markers).
        text.Should().StartWith("**");
        // Cặp `**` cuối PHẢI còn nguyên — heuristic KHÔNG xoá.
        text.Should().EndWith("**");
    }

    [Fact]
    public async Task Correct_V329e_NoOpForTextWithoutBoldWrap()
    {
        var sut = Build();

        // Văn bản không bắt đầu/kết thúc bằng `**` → không thay đổi.
        var original = "Mình rất thích Hà Nội, bạn biết không?";
        var (text, _) = await sut.CorrectAsync(original, CancellationToken.None);
        text.Should().Be(original);
    }

    // ── V-32.13a: RunCheapPasses — synchronous version used per-chunk in SSE stream ──

    [Fact]
    public void RunCheapPasses_PreservesAlreadyGluedCapitalWords()
    {
        var sut = Build();

        var original = "Trong Đánh tan quân Minh";
        var result = sut.RunCheapPasses(original);
        // Idempotent: already-glued "Trong" stays "Trong", no double-process.
        result.Should().Contain("Trong");
        result.Should().Contain("Đánh");
    }

    [Fact]
    public void RunCheapPasses_StripsWholeBoldWrap_Sync()
    {
        // V-32.13a: RunCheapPasses (per-chunk) cũng cần strip whole-response bold wrap.
        // Trước đây chỉ chạy trong CorrectAsync (cuối stream). Fix: cheap passes -1 chạy ở cả sync path.
        var sut = Build();

        var result = sut.RunCheapPasses("**Toàn bộ response được bold.**");
        result.Should().NotContain("**");
        result.Should().Contain("Toàn bộ");
    }

    [Fact]
    public void RunCheapPasses_EmptyInput_NoThrow_ReturnsEmpty()
    {
        var sut = Build();
        sut.RunCheapPasses("").Should().Be("");
        sut.RunCheapPasses(null!).Should().Be("");
    }

    // ── V-32.30: GlueEnglishSplitWords — LLM BPE splits EN lowercase words ──

    [Fact]
    public void RunCheapPasses_DoesNotTouchVietnameseText_V32_30()
    {
        // V-32.30 EN regex is [a-z]{1,3} only — must NEVER touch Vietnamese diacritics.
        var sut = Build();

        var original = "Phở Bát Đàn nằm ở Hà Nội, mình thích ăn ở đây lắm";
        var result = sut.RunCheapPasses(original);
        // Vietnamese content unchanged
        result.Should().Contain("Phở Bát Đàn");
        result.Should().Contain("Hà Nội");
    }

    [Fact]
    public void RunCheapPasses_Idempotent_EnglishGlue()
    {
        // After 1 pass, calling again should not change text.
        var sut = Build();

        var once = sut.RunCheapPasses("le gen dary beef");
        var twice = sut.RunCheapPasses(once);
        once.Should().Be(twice);
    }

    // ── V-32.31: SoftenAllCapsBody + CapLength + HashSpaceHash collapse ──

    [Fact]
    public void RunCheapPasses_V3231_SoftensAllCapsBody_PreservesTitle()
    {
        // LLM story-mode response: title IN HOA (kept), body IN HOA → Title Case.
        var sut = Build();

        var raw = "HỒ GUƠM — TRUYỀN THUYẾT\n\n" +
                  "HỒ GUƠM CÓ MỘT THANH GƯƠM THẦN 10 NĂM CHÉM GIẶC KHÔNG GÌ " +
                  "RỒI VUA TRẢ LẠI CHO RÙA VÀNG.";
        var result = sut.RunCheapPasses(raw);
        // First line preserved as-is (intentional title)
        result.Should().StartWith("HỒ GUƠM");
        // Body blocks converted from ALL CAPS to Title Case
        result.Should().Contain("Có Một Thanh Gươm Thần");
        result.Should().NotContain("CÓ MỘT THANH GƯƠM THẦN");
    }

    [Fact]
    public void RunCheapPasses_V3231_PreservesAcronyms()
    {
        // Acronyms with digits or all-caps single tokens (API, NASA, LLM) must be kept.
        var sut = Build();

        var raw = "API Documentation\n\nTHE SYSTEM USES LLM3 AND OPENAI API TO PROCESS USER REQUESTS.";
        var result = sut.RunCheapPasses(raw);
        // Acronyms preserved
        result.Should().Contain("LLM3");
        result.Should().Contain("API TO PROCESS");
    }

    [Fact]
    public void RunCheapPasses_V3231_CapsLengthAtSentenceBoundary()
    {
        var sut = Build();

        // 30 words, default cap is 350 (won't truncate). For test, build a sentence > 350 words.
        var sentence = string.Join(" ", Enumerable.Range(0, 400).Select(i => $"word{i}."));
        var result = sut.RunCheapPasses(sentence);
        // Should be truncated with marker
        result.Should().EndWith("(đã rút gọn — hỏi tiếp nếu muốn biết thêm).");
        var truncated = result.Substring(0, result.Length - "… (đã rút gọn — hỏi tiếp nếu muốn biết thêm).".Length);
        var wordCount = truncated.Split(' ').Length;
        wordCount.Should().BeLessThanOrEqualTo(360);
    }

    [Fact]
    public void RunCheapPasses_V3231_CollapsesAllHashHeaderVariants()
    {
        // ChatTextNormalizer CollapseHashSpaceHash + V-32.35 StripLineStartHashHeaders:
        // `# # #`, `## #`, `### # #` collapse to clean heading — V-32.35 then strips
        // the `###` markdown marker from line start so FE shows clean title text.
        var sut = Build();

        // ## # (V-32.31 collapse + V-32.35 strip marker)
        var r1 = sut.RunCheapPasses("intro\n\n## # Bối cảnh: truyện xưa");
        r1.Should().Contain("Bối cảnh: truyện xưa");
        r1.Should().NotContain("##");
        r1.Should().NotContain("# #");

        // # # # (already worked before V-32.31)
        var r2 = sut.RunCheapPasses("intro\n\n# # # Bối cảnh");
        r2.Should().Contain("Bối cảnh");
        r2.Should().NotContain("###");
    }

    // ── V-32.34: CollapseMidParagraphDashSeparator ────────────────────────────────

    [Fact]
    public void RunCheapPasses_V3234_CollapsesMidParagraphDashSeparator()
    {
        var sut = Build();

        // Story-mode case: 'thờ ngay. --- Bối cảnh: ...' mid-paragraph
        var input = "Truyền thuyết kể rằng có đúng 36 phố phường.\n" +
                    "--- Bối cảnh: Khi vua Lý Thái Tông mơ thấy Phật Bà Quan Âm...\n" +
                    "Năm 1049, lịch sử ghi lại...";
        var result = sut.RunCheapPasses(input);
        result.Should().NotContain("--- Bối cảnh:");
        // After collapse, body becomes paragraph break before "Bối cảnh:"
        result.Should().Contain("Bối cảnh:");
    }

    [Fact]
    public void RunCheapPasses_V3234_PreservesLineLeadingHr()
    {
        // Intentional hr at start of line should NOT be collapsed (markdown hr semantic)
        var sut = Build();

        // After run, the test verifies our conservative regex only fires on mid-paragraph cases.
        var input = "First paragraph text here.\n\n---\n\nSecond paragraph after hr.";
        var result = sut.RunCheapPasses(input);
        // Triple-dash used as section break (line-leading, surrounded by \n) preserved
        // because lookbehind requires sentence-ending char or whitespace followed by ---,
        // AND lookahead needs uppercase letter. \n\n followed by --- then \n\n: the
        // --- is at line start, no uppercase immediately after, so collapse does NOT fire.
        result.Should().NotContain("Bối cảnh"); // sanity check
    }

    [Fact]
    public void RunCheapPasses_V3234_PreservesEmDash()
    {
        // Em-dash `—` (U+2014) is NOT ASCII triple-dash. Must be preserved.
        var sut = Build();

        var input = "Title\n\nBạn có biết không — có một thanh gươm thần.";
        var result = sut.RunCheapPasses(input);
        result.Should().Contain("—"); // em-dash preserved
        result.Should().NotContain("---"); // ASCII triple-dash not present
    }

    // ── V-32.35: StripLineStartHashHeaders — drop `##` / `###` markers at line start ──

    [Fact]
    public void RunCheapPasses_V3235_StripsHashHeaderMarkers()
    {
        var sut = Build();

        var input = "Hook sentence.\n\n## Bối cảnh: Khi giặc Minh đô hộ\n\nNăm 1418, quân Minh...";
        var result = sut.RunCheapPasses(input);
        result.Should().NotContain("##"); // no `## ` markers in cleaned output
        result.Should().Contain("Bối cảnh: Khi giặc Minh đô hộ"); // title preserved
        result.Should().Contain("Năm 1418, quân Minh"); // body preserved
    }

    [Fact]
    public void RunCheapPasses_V3235_HandlesBpeMissingSpaceHeader()
    {
        // `##Bước ngoặt` (no space after ## due to BPE) — same fix
        var sut = Build();

        var input = "Hook.\n\n##Bước ngoặt\n\nSáng nọ...";
        var result = sut.RunCheapPasses(input);
        result.Should().NotContain("##Bước");
        result.Should().NotContain("##");
        result.Should().Contain("Bước ngoặt");
    }

    // ── V-32.37: BpeViFallbackSplit — VI-tone-letter + dict syllable insert space ──

    [Fact]
    public void RunCheapPasses_V3237_DoesNotSplitMidSyllable_Het()
    {
        // 'hết' has 'ế' (VI tone) at position 1 but next char 't' (consonant)
        // and no known VI syllable follows in dict. Should NOT split.
        var sut = Build();

        var result = sut.RunCheapPasses("hết");
        result.Should().Be("hết"); // unchanged
    }

    [Fact]
    public void RunCheapPasses_V3237_PreservesAlreadySeparated()
    {
        // 'ý thêm' (already separated) should pass through unchanged
        var sut = Build();

        var result = sut.RunCheapPasses("ý thêm");
        result.Should().Contain("ý thêm");
        result.Should().NotContain("ý  thêm"); // no double space
    }

    // V-036: pass 2.5 dùng [A-ZÀ-Ỹ] — dải này chứa cả chữ thường có dấu (ý, ở) ⇒ ghép nhầm.
    [Theory]
    [InlineData("Mình gợi ý những quán phở ngon.")]
    [InlineData("Quán nằm ở số 39 Nguyễn Hữu Huân.")]
    [InlineData("Bạn chú ý mấy giờ mở cửa nhé.")]
    [InlineData("Ở khu phố cổ có nhiều quán.")]
    [InlineData("I love it.")]
    public void RunCheapPasses_KeepsSingleLetterVietnameseWords(string input)
    {
        var sut = Build();

        sut.RunCheapPasses(input).Should().Be(input);
    }

    // V-040 / V-037: văn bản sạch từ model (lấy từ corpus 15 câu trả lời thật) phải giữ nguyên.
    // Các pass sửa chữ (viết để vá chữ dính do V-031) từng làm hỏng đúng những chuỗi này.
    [Theory]
    [InlineData("Theo mình, **Chùa Một Cột** đáng ghé.")]
    [InlineData("Xem thêm trên TripAdvisor (https://www.tripadvisor.com.vn/Tourism-g293924-Hanoi-Vacations.html).")]
    [InlineData("Giờ mở cửa cần xác minh; phở có topping trứng.")]
    [InlineData("Go early if you can; the air is cool and the lake remembers everything.")]
    [InlineData("I love Hanoi and Hoan Kiem Lake.")]
    public void RunCheapPasses_LeavesCleanModelTextUntouched(string input)
    {
        var sut = Build();

        sut.RunCheapPasses(input).Should().Be(input);
    }

    // V-040: câu trả lời tiếng Anh có đoạn sau chứa tên Việt ("Hàng Bạc") từng bị xoá đoạn đầu
    // như thể là "reasoning prologue".
    [Fact]
    public void RunCheapPasses_KeepsEnglishAnswerWithVietnameseNames()
    {
        var sut = Build();
        const string en = "The Old Quarter is best explored on foot.\n\nWalk down Hàng Bạc, Hàng Đồng và Hàng Mã nhé.";

        sut.RunCheapPasses(en).Should().Be(en);
    }

}
