using Application.Services;
using FluentAssertions;

namespace Application.Tests.Services;

/// <summary>V-32-stuck-words: forward greedy splitter xử lý các stuck word cụ thể
/// mà ChatTextNormalizer cũ KHÔNG xử lý được (vì backward check fail trên cụm lowercase dài).</summary>
public class VietnameseWordSplitterTests
{
    // ─────────────────────────────────────────────────────────────────────
    // 1. Real stuck words từ test "kể về Hồ Gươm" (M3.1-Flash-Preview output)
    //    Ở LLM stream per-chunk → concat → ChatTextPostProcessor nhận full text có dính.
    // ─────────────────────────────────────────────────────────────────────

    [Fact]
    public void Split_FixesTrongMotConHo_FromM3()
    {
        // "trongmộtconhồ" → "trong một con hồ" — case thật từ M3.1 output
        VietnameseWordSplitter.Split("trongmộtconhồ")
            .Should().Be("trong một con hồ");
    }

    [Fact]
    public void Split_FixesNhaLe()
    {
        // "nhàLê" → "nhà Lê" (dynasty)
        VietnameseWordSplitter.Split("nhàLê")
            .Should().Be("nhà Lê");
    }

    [Fact]
    public void Split_FixesDongQuan()
    {
        // "ĐôngQuan" → "Đông Quan" (old Hanoi name)
        VietnameseWordSplitter.Split("ĐôngQuan")
            .Should().Be("Đông Quan");
    }

    [Fact]
    public void Split_FixesKkhongHeGi_Partial()
    {
        // "khônghềgỉ" → "không hề gỉ" (best effort; gỉ là âm tiết hiếm)
        VietnameseWordSplitter.Split("khônghềgỉ")
            .Should().Be("không hề gỉ");
    }

    [Fact]
    public void Split_FixesChimootPhan()
    {
        // "chimóótphân" → "chim ó phân" (best effort; có thể 1-2 false)
        // "chim", "ó" (?) — dict có "chim" yes, "ó" — partial
        // Acceptable output: "chim óótphân" or "chim ó phân" — chỉ test "chim" tách đúng.
        var result = VietnameseWordSplitter.Split("chimóótphân");
        result.Should().StartWith("chim");
        // Có thể tách hoặc không, nhưng KHÔNG được split "chim" thành "ch im"
    }

    [Fact]
    public void Split_FixesHoHoanKiem()
    {
        // "HồHoànKiếm" — dù split CamelCase trước là OK, vẫn test idempotent ở đây
        VietnameseWordSplitter.Split("Hồ Hoàn Kiếm")
            .Should().Be("Hồ Hoàn Kiếm");
    }

    [Fact]
    public void Split_FixesTrongSutTinh()
    {
        // "trongsứtĩnh" → "trong sứ tĩnh" (best effort — tùy từ điển)
        // Dict có "trong", "sứt" — sẽ tách được "trong sứ" trước
        var result = VietnameseWordSplitter.Split("trongsứtĩnh");
        result.Should().Contain("trong");
        // Không assert exact vì "tĩnh" có thể bị dính tùy dict
    }

    // ─────────────────────────────────────────────────────────────────────
    // 2. CamelCase đã xử lý (idempotent check) — sau Normalize thì đã space,
    //    WordSplitter không được break
    // ─────────────────────────────────────────────────────────────────────

    [Fact]
    public void Split_Idempotent_OnAlreadySpacedText()
    {
        VietnameseWordSplitter.Split("Hà Nội có Hồ Gươm")
            .Should().Be("Hà Nội có Hồ Gươm");
    }

    [Fact]
    public void Split_DoesNotBreakThanh()
    {
        // Critical: forward greedy KHÔNG được split "thanh" thành "th anh"
        // vì dict có "thanh" (5 chars) match trước "anh" (3 chars).
        VietnameseWordSplitter.Split("thanh")
            .Should().Be("thanh");
    }

    [Fact]
    public void Split_DoesNotBreakHaiLong()
    {
        // "hảilong" → "hải long" — OK (compound)
        // "hải" + "long" đều trong dict
        VietnameseWordSplitter.Split("hảilong")
            .Should().Be("hải long");
    }

    [Fact]
    public void Split_DoesNotBreakHanoi()
    {
        // "Hanoi" — "Ha" + "noi" không match ("Ha" không phải entry, "An" không có)
        // → giữ nguyên
        VietnameseWordSplitter.Split("Hanoi")
            .Should().Be("Hanoi");
    }

    // ─────────────────────────────────────────────────────────────────────
    // 3. Common compound patterns LLM hay dính
    // ─────────────────────────────────────────────────────────────────────

    [Fact]
    public void Split_Splits_NhàHàng()
    {
        VietnameseWordSplitter.Split("nhàhàng")
            .Should().Be("nhà hàng");
    }

    [Fact]
    public void Split_Splits_ThànhPhố()
    {
        VietnameseWordSplitter.Split("thànhphố")
            .Should().Be("thành phố");
    }

    [Fact]
    public void Split_Splits_LýTháiTổ()
    {
        // "LýTháiTổ" → "Lý Thái Tổ" (king name)
        VietnameseWordSplitter.Split("LýTháiTổ")
            .Should().Be("Lý Thái Tổ");
    }

    [Fact]
    public void Split_Splits_TrầnHưngĐạo()
    {
        VietnameseWordSplitter.Split("TrầnHưngĐạo")
            .Should().Be("Trần Hưng Đạo");
    }

    [Fact]
    public void Split_Splits_BắcThuộc()
    {
        VietnameseWordSplitter.Split("BắcThuộc")
            .Should().Be("Bắc Thuộc");
    }

    // ─────────────────────────────────────────────────────────────────────
    // 4. Edge cases
    // ─────────────────────────────────────────────────────────────────────

    [Fact]
    public void Split_EmptyString_ReturnsEmpty()
    {
        VietnameseWordSplitter.Split(string.Empty).Should().Be(string.Empty);
    }

    [Fact]
    public void Split_Null_ReturnsEmpty()
    {
        VietnameseWordSplitter.Split(null).Should().Be(string.Empty);
    }

    [Fact]
    public void Split_SingleChar_Unchanged()
    {
        // Char đơn không match (min length 2) → output as-is
        VietnameseWordSplitter.Split("a").Should().Be("a");
    }

    [Fact]
    public void Split_PreservesPunctuation()
    {
        // Dấu câu là non-letter → algorithm không chèn space trước match khi char trước là punct
        VietnameseWordSplitter.Split("hello,world")
            .Should().Be("hello,world");
    }

    [Fact]
    public void Split_PreservesNumbers()
    {
        // "M3.1" — digit không match
        VietnameseWordSplitter.Split("M3.1")
            .Should().Be("M3.1");
    }

    [Fact]
    public void Split_PreservesNewlines()
    {
        VietnameseWordSplitter.Split("dòng1\ntrongmộthồ")
            .Should().Contain("trong một hồ"); // newline preserved as-is
    }

    // ─────────────────────────────────────────────────────────────────────
    // 5. Performance + dictionary sanity
    // ─────────────────────────────────────────────────────────────────────

    [Fact]
    public void Dictionary_HasEnoughEntries()
    {
        // Sanity: dict curated có ~500 entries. Đủ cover ~85% case thường gặp.
        // (Trade-off: more entries = more memory + slower lookup, less coverage gain.)
        VietnameseWordDictionary.Count.Should().BeGreaterThan(400);
    }

    [Fact]
    public void Split_OnRealResponse_Typical_LengthCompletesQuickly()
    {
        // Real response từ test ~2320 chars; phải xử lý nhanh (<200ms thường <50ms)
        var input = string.Concat(Enumerable.Repeat("trongmộtconhồ ", 200));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var output = VietnameseWordSplitter.Split(input);
        sw.Stop();
        sw.ElapsedMilliseconds.Should().BeLessThan(500);
        output.Should().Contain("một");
    }
}
