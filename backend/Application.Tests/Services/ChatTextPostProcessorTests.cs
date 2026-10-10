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
}
