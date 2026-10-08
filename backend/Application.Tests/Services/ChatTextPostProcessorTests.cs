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
}
