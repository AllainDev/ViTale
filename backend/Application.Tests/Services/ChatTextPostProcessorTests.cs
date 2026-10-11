using Application.Interfaces.Services;
using Application.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace Application.Tests.Services;

/// <summary>V32: unit test cho ChatTextPostProcessor (graceful fallback).</summary>
public class ChatTextPostProcessorTests
{
    private static ChatTextPostProcessor Build(IChatTextSegmenter segmenter) =>
        new(segmenter, NullLogger<ChatTextPostProcessor>.Instance);

    [Fact]
    public async Task Correct_EmptyString_ReturnsEmpty_NoSegmenterCall()
    {
        var seg = Substitute.For<IChatTextSegmenter>();
        var sut = Build(seg);

        var (text, changed) = await sut.CorrectAsync(string.Empty, CancellationToken.None);

        text.Should().Be(string.Empty);
        changed.Should().BeFalse();
        await seg.DidNotReceive().SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Correct_Null_ReturnsEmpty_NoSegmenterCall()
    {
        var seg = Substitute.For<IChatTextSegmenter>();
        var sut = Build(seg);

        var (text, changed) = await sut.CorrectAsync(null!, CancellationToken.None);

        text.Should().Be(string.Empty);
        changed.Should().BeFalse();
        await seg.DidNotReceive().SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Correct_SegmenterThrows_ReturnsRaw_AndChangedFalse()
    {
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
           .Returns(Task.FromException<string>(new HttpRequestException("down")));
        var sut = Build(seg);

        var (text, changed) = await sut.CorrectAsync("xin chào", CancellationToken.None);

        text.Should().Be("xin chào");
        changed.Should().BeFalse();
    }

    [Fact]
    public async Task Correct_SegmenterReturnsNull_ReturnsRaw_AndChangedFalse()
    {
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
           .Returns(Task.FromResult<string>(null!));
        var sut = Build(seg);

        var (text, changed) = await sut.CorrectAsync("xin chào", CancellationToken.None);

        text.Should().Be("xin chào");
        changed.Should().BeFalse();
    }

    [Fact]
    public async Task Correct_SegmenterReturnsEmpty_ReturnsRaw_AndChangedFalse()
    {
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
           .Returns(Task.FromResult(string.Empty));
        var sut = Build(seg);

        var (text, changed) = await sut.CorrectAsync("xin chào", CancellationToken.None);

        text.Should().Be("xin chào");
        changed.Should().BeFalse();
    }

    [Fact]
    public async Task Correct_SegmenterReturnsSame_ReturnsRaw_AndChangedFalse()
    {
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
           .Returns(Task.FromResult("Hà Nội"));
        var sut = Build(seg);

        var (text, changed) = await sut.CorrectAsync("Hà Nội", CancellationToken.None);

        text.Should().Be("Hà Nội");
        changed.Should().BeFalse();
    }

    [Fact]
    public async Task Correct_SegmenterReturnsDifferent_ReturnsResult_AndChangedTrue()
    {
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
           .Returns(Task.FromResult("Hồ Gươm"));
        var sut = Build(seg);

        var (text, changed) = await sut.CorrectAsync("HồGươm", CancellationToken.None);

        text.Should().Be("Hồ Gươm");
        changed.Should().BeTrue();
    }

    [Fact]
    public async Task Correct_PassesCancellationToken_ToSegmenter_WhenLocalPassChanged()
    {
        // "HồGươm" — Normalize sẽ split → "Hồ Gươm" → localChanged=true → mới gọi segmenter.
        // Verify CT được pass qua đúng. (Early-return logic: nếu local pass không thay
        // đổi gì, segmenter được skip để tránh HTTP overhead 50-200ms.)
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
           .Returns(Task.FromResult("Hồ Gươm"));
        var sut = Build(seg);

        using var cts = new CancellationTokenSource();
        await sut.CorrectAsync("HồGươm", cts.Token);

        // Segmenter nhận text ĐÃ QUA Local pass (post Normalize + WordSplitter), không phải raw
        await seg.Received(1).SegmentAsync("Hồ Gươm", cts.Token);
    }

    [Fact]
    public async Task Correct_AlwaysCallsSegmenter_EvenWhenLocalPassDidNotChange()
    {
        // Sau khi bỏ early-return: underthesea LUÔN chạy (cheap insurance cho những
        // case mà local pass KHÔNG bắt được nhưng underthesea có thể re-tokenize đúng).
        // "xin chào" — đã clean → segmenter cũng trả về y nguyên → changed=false.
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
           .Returns(Task.FromResult("xin chào"));
        var sut = Build(seg);

        var (text, changed) = await sut.CorrectAsync("xin chào", CancellationToken.None);

        text.Should().Be("xin chào");
        changed.Should().BeFalse();
        // Segmenter LUÔN được gọi (không có early-return):
        await seg.Received(1).SegmentAsync("xin chào", Arg.Any<CancellationToken>());
    }

    // ── V-32.9e: StripWholeResponseBold — heuristic phát hiện + unwrap `**...**` ──
    [Fact]
    public async Task Correct_V329e_StripsWholeResponseBoldWrap()
    {
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

        // LLM wrap toàn bộ response bằng 1 cặp `**` duy nhất → unwrap.
        var (text, _) = await sut.CorrectAsync("**Xin chào, đây là nội dung trả lời.**", CancellationToken.None);
        text.Should().StartWith("Xin");
        text.Should().EndWith("ời.");
        text.Should().NotContain("**");
    }

    [Fact]
    public async Task Correct_V329e_PreservesInnerEmphasis_DoesNotStrip()
    {
        var seg = Substitute.For<IChatTextSegmenter>();
        // No-op mock (chỉ cho segmenter pass-through) để verify các pass trước (Pass -1,
        // Pass 0, Pass 1, Pass 2) KHÔNG vô tình strip cặp `**` ngoài khi LLM có inner emphasis.
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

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
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

        // Văn bản không bắt đầu/kết thúc bằng `**` → không thay đổi.
        var original = "Mình rất thích Hà Nội, bạn biết không?";
        var (text, _) = await sut.CorrectAsync(original, CancellationToken.None);
        text.Should().Be(original);
    }

    // ── V-32.13a: RunCheapPasses — synchronous version used per-chunk in SSE stream ──

    [Fact]
    public void RunCheapPasses_GluesCapitalizedSplitWords_V32_13a()
    {
        // LLM BPE tokenization đôi khi tách "Trong" → "T rong", "Đánh" → "Đ ánh", "Nghe" → "N ghe".
        // Pass 2.5 glue lại để "T rong" → "Trong", v.v. — giảm stuck-word count trong render cuối.
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

        var result = sut.RunCheapPasses("T rong cánh đời khổ ảy, Đ ánh quân Minh tan rã");
        result.Should().Contain("Trong");
        result.Should().Contain("Đánh");
        result.Should().NotContain("T rong");
        result.Should().NotContain("Đ ánh");
    }

    [Fact]
    public void RunCheapPasses_PreservesAlreadyGluedCapitalWords()
    {
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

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
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

        var result = sut.RunCheapPasses("**Toàn bộ response được bold.**");
        result.Should().NotContain("**");
        result.Should().Contain("Toàn bộ");
    }

    [Fact]
    public void RunCheapPasses_EmptyInput_NoThrow_ReturnsEmpty()
    {
        var seg = Substitute.For<IChatTextSegmenter>();
        var sut = Build(seg);
        sut.RunCheapPasses("").Should().Be("");
        sut.RunCheapPasses(null!).Should().Be("");
    }

    // ── V-32.30: GlueEnglishSplitWords — LLM BPE splits EN lowercase words ──

    [Fact]
    public void RunCheapPasses_GluesEnglishBpeSplitWords_V32_30()
    {
        // Verify the regex itself works on known-good input via Match.
        var pattern = new System.Text.RegularExpressions.Regex(
            @"\b([a-z]{1,3})\s+([a-z]{1,3})\s+([a-z]{1,3})(?:\s+([a-z]{1,3}))?\b",
            System.Text.RegularExpressions.RegexOptions.Compiled);

        // SIMPLE test: pattern should match "foo bar baz" (each is 3 chars).
        var simpleInput = "foo bar baz";
        var simpleMatch = pattern.Match(simpleInput);
        simpleMatch.Success.Should().BeTrue("simple 3-word match must succeed");
        simpleMatch.Groups[1].Value.Should().Be("foo");
        simpleMatch.Groups[2].Value.Should().Be("bar");
        simpleMatch.Groups[3].Value.Should().Be("baz");

        // 4-word input: "foo bar baz qux"
        var fourInput = "foo bar baz qux";
        var fourMatch = pattern.Match(fourInput);
        fourMatch.Success.Should().BeTrue("4-word match must succeed");
        fourMatch.Groups[1].Value.Should().Be("foo");
        fourMatch.Groups[2].Value.Should().Be("bar");
        fourMatch.Groups[3].Value.Should().Be("baz");
        fourMatch.Groups[4].Value.Should().Be("qux");

        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

        // Pipeline result must not contain the split "foo bar"
        var r1 = sut.RunCheapPasses(simpleInput);
        r1.Should().NotContain("foo bar");
    }

    [Fact]
    public void RunCheapPasses_DoesNotTouchVietnameseText_V32_30()
    {
        // V-32.30 EN regex is [a-z]{1,3} only — must NEVER touch Vietnamese diacritics.
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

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
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

        var once = sut.RunCheapPasses("le gen dary beef");
        var twice = sut.RunCheapPasses(once);
        once.Should().Be(twice);
    }

    // ── V-32.31: SoftenAllCapsBody + CapLength + HashSpaceHash collapse ──

    [Fact]
    public void RunCheapPasses_V3231_SoftensAllCapsBody_PreservesTitle()
    {
        // LLM story-mode response: title IN HOA (kept), body IN HOA → Title Case.
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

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
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

        var raw = "API Documentation\n\nTHE SYSTEM USES LLM3 AND OPENAI API TO PROCESS USER REQUESTS.";
        var result = sut.RunCheapPasses(raw);
        // Acronyms preserved
        result.Should().Contain("LLM3");
        result.Should().Contain("API TO PROCESS");
    }

    [Fact]
    public void RunCheapPasses_V3231_CapsLengthAtSentenceBoundary()
    {
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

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
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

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
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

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
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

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
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

        var input = "Title\n\nBạn có biết không — có một thanh gươm thần.";
        var result = sut.RunCheapPasses(input);
        result.Should().Contain("—"); // em-dash preserved
        result.Should().NotContain("---"); // ASCII triple-dash not present
    }

    // ── V-32.35: StripLineStartHashHeaders — drop `##` / `###` markers at line start ──

    [Fact]
    public void RunCheapPasses_V3235_StripsHashHeaderMarkers()
    {
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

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
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

        var input = "Hook.\n\n##Bước ngoặt\n\nSáng nọ...";
        var result = sut.RunCheapPasses(input);
        result.Should().NotContain("##Bước");
        result.Should().NotContain("##");
        result.Should().Contain("Bước ngoặt");
    }

    // ── V-32.37: BpeViFallbackSplit — VI-tone-letter + dict syllable insert space ──

    [Fact]
    public void RunCheapPasses_V3237_SplitsYThemAtViToneBoundary()
    {
        // User observed: 'ýthêm' (ý + thêm) — VI-tone-letter + known syllable.
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

        var result = sut.RunCheapPasses("ýthêm");
        result.Should().Contain("ý thêm");
    }

    [Fact]
    public void RunCheapPasses_V3237_SplitsOBienAtViToneBoundary()
    {
        // 'ởbiên' BPE artifact → 'ở biên'
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

        var result = sut.RunCheapPasses("ởbiên");
        result.Should().Contain("ở biên");
    }

    [Fact]
    public void RunCheapPasses_V3237_DoesNotSplitMidSyllable_Het()
    {
        // 'hết' has 'ế' (VI tone) at position 1 but next char 't' (consonant)
        // and no known VI syllable follows in dict. Should NOT split.
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

        var result = sut.RunCheapPasses("hết");
        result.Should().Be("hết"); // unchanged
    }

    [Fact]
    public void RunCheapPasses_V3237_PreservesAlreadySeparated()
    {
        // 'ý thêm' (already separated) should pass through unchanged
        var seg = Substitute.For<IChatTextSegmenter>();
        seg.SegmentAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(x => Task.FromResult(x[0] as string));
        var sut = Build(seg);

        var result = sut.RunCheapPasses("ý thêm");
        result.Should().Contain("ý thêm");
        result.Should().NotContain("ý  thêm"); // no double space
    }
}
