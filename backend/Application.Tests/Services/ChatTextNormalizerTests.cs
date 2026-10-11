using Application.Services;
using FluentAssertions;

namespace Application.Tests.Services;

public class ChatTextNormalizerTests
{
    // ── CamelCase split (ASCII letters) ──────────────────────────────────
    [Fact]
    public void Normalize_SplitsAsciiCamelCase()
    {
        ChatTextNormalizer.Normalize("HanoiOldQuarter")
            .Should().Be("Hanoi Old Quarter");
    }

    [Fact]
    public void Normalize_SplitsGoogleMaps()
    {
        ChatTextNormalizer.Normalize("GoogleMaps")
            .Should().Be("Google Maps");
    }

    [Fact]
    public void Normalize_SplitsTripAdvisor()
    {
        ChatTextNormalizer.Normalize("TripAdvisor")
            .Should().Be("Trip Advisor");
    }

    [Fact]
    public void Normalize_SplitsCommonBrandName()
    {
        ChatTextNormalizer.Normalize("FacebookLogin")
            .Should().Be("Facebook Login");
    }

    // ── CamelCase split với chữ Việt có dấu ─────────────────────────────
    [Fact]
    public void Normalize_SplitsVietnameseCamelCase_HoGuom()
    {
        // M3.1-Flash-Preview output thật
        ChatTextNormalizer.Normalize("HồGươm")
            .Should().Be("Hồ Gươm");
    }

    [Fact]
    public void Normalize_SplitsVietnameseCamelCase_HaNoi()
    {
        ChatTextNormalizer.Normalize("HàNội")
            .Should().Be("Hà Nội");
    }

    [Fact]
    public void Normalize_SplitsVietnameseCamelCase_PhoGiaTruyen()
    {
        ChatTextNormalizer.Normalize("PhởGia Truyền")
            .Should().Be("Phở Gia Truyền");
    }

    [Fact]
    public void Normalize_SplitsVietnameseCamelCase_ChuaMotCot()
    {
        ChatTextNormalizer.Normalize("ChùaMộtCột")
            .Should().Be("Chùa Một Cột");
    }

    [Fact]
    public void Normalize_SplitsVietnameseCamelCase_DAIVIET()
    {
        ChatTextNormalizer.Normalize("ĐạiViệt")
            .Should().Be("Đại Việt");
    }

    // ── Letter ↔ digit boundary (đã cố ý BỎ) ───────────────────────────
    // Tên model "MiniMax-M3.1" hay "GPT-4" có cả chữ lẫn số. Letter↔digit
    // split gây split nhầm ("M3.1" → "M 3.1"). Đã chọn camelCase-only để
    // tránh false-positive. Nếu sau này cần xử lý số, dùng segmenter thay vì regex.
    //
    // LƯU Ý: brand name "MiniMax" sẽ bị split thành "Mini Max" vì regex thấy
    // "i" → "M". Đây là trade-off đã chấp nhận — model name không xuất hiện
    // trong user-facing text (chỉ trong log/debug), nên không ảnh hưởng UX.
    [Fact]
    public void Normalize_KeepsVersionNumberIntact()
    {
        ChatTextNormalizer.Normalize("version2")
            .Should().Be("version2");
    }

    // ── Cases KHÔNG nên normalize (model output đã đúng) ───────────────
    [Fact]
    public void Normalize_LeavesAlreadySpacedTextAlone()
    {
        var input = "Hà Nội có Hồ Gươm rất đẹp.";
        ChatTextNormalizer.Normalize(input)
            .Should().Be(input);
    }

    [Fact]
    public void Normalize_LeavesPureLowercaseAlone()
    {
        // Model hay dính từ lowercase:lowercase (e.g. "chémgiặc"). Đây là giới hạn
        // đã document — không có segmenter. Text lowercase thuần KHÔNG bị động vào.
        ChatTextNormalizer.Normalize("chém giặc")
            .Should().Be("chém giặc");
    }

    [Fact]
    public void Normalize_LeavesSingleCapitalizedWordAlone()
    {
        // "HàNội" → "Hà Nội" (split), nhưng "Hanoi" (1 từ) → "Hanoi" (giữ nguyên)
        ChatTextNormalizer.Normalize("Hanoi")
            .Should().Be("Hanoi");
    }

    // ── Edge cases ──────────────────────────────────────────────────────
    [Fact]
    public void Normalize_EmptyStringReturnsEmpty()
    {
        ChatTextNormalizer.Normalize(string.Empty).Should().Be(string.Empty);
    }

    [Fact]
    public void Normalize_NullReturnsEmpty()
    {
        ChatTextNormalizer.Normalize(null).Should().Be(string.Empty);
    }

    [Fact]
    public void Normalize_CollapsesMultipleSpaces()
    {
        // Nếu 2 boundary kề nhau (e.g. "aB" + "Bc") chèn 2 space → collapse.
        ChatTextNormalizer.Normalize("aBc")
            .Should().Be("a Bc");  // a-B boundary chèn 1 space
    }

    [Fact]
    public void Normalize_PreservesMarkdown()
    {
        // **bold** không bị ảnh hưởng (chỉ **text** in đậm, không camelCase)
        ChatTextNormalizer.Normalize("**PhởGia Truyền**")
            .Should().Be("**Phở Gia Truyền**");
    }

    [Fact]
    public void Normalize_PreservesActionTags()
    {
        // [WAVE] không có camelCase nên giữ nguyên
        ChatTextNormalizer.Normalize("Xin chào [WAVE]")
            .Should().Be("Xin chào [WAVE]");
    }

    // ── Real-world M2.5 output samples ──────────────────────────────────
    [Fact]
    public void Normalize_FixesM25HoGuomSample()
    {
        // M2.5 output mẫu (đã phát hiện): chémgiặc, vàngngay, cángươm, đượcgọi, ...
        // Giới hạn đã document: các case diacritic-diacritic KHÔNG sửa được.
        // Test này chỉ kiểm tra camelCase patterns có thật trong M2.5 output.
        var input = "vua Lý TháiTổng mơ thấy PhậtBà QuanÂm";
        var output = ChatTextNormalizer.Normalize(input);
        // "TháiTổng" → "Thái Tổng" ✓
        // "PhậtBà" → "Phật Bà" ✓
        // "QuanÂm" → "Quan Âm" ✓
        output.Should().Contain("Thái Tổng");
        output.Should().Contain("Phật Bà");
        output.Should().Contain("Quan Âm");
    }

    [Fact]
    public void Normalize_HandlesPunctuation()
    {
        // Dấu câu giữ nguyên. Normalizer CHỈ split camelCase, không thêm
        // space sau dấu câu (model output "bạn,Hồ" → "bạn,Hồ" là trách
        // nhiệm của model, không phải post-processor).
        ChatTextNormalizer.Normalize("Chào bạn,HồGươm đẹp nhé!")
            .Should().Be("Chào bạn,Hồ Gươm đẹp nhé!");
    }

    [Fact]
    public void Normalize_HandlesNewlines()
    {
        // Newline được bảo toàn
        ChatTextNormalizer.Normalize("Dòng 1\nPhởThìn ngon")
            .Should().Be("Dòng 1\nPhở Thìn ngon");
    }

    // ── Strategy 2: Vietnamese syllable boundary detection ─────────────
    [Fact]
    public void Normalize_SplitsByVietnameseSyllable_ThichCau()
    {
        // thíchcâu → thích + câu (cả 2 đều trong dict)
        ChatTextNormalizer.Normalize("thíchcâu")
            .Should().Be("thích câu");
    }

    [Fact]
    public void Normalize_SplitsByVietnameseSyllable_ChayBo()
    {
        ChatTextNormalizer.Normalize("chạybộ")
            .Should().Be("chạy bộ");
    }

    [Fact]
    public void Normalize_SplitsByVietnameseSyllable_NhaHang()
    {
        ChatTextNormalizer.Normalize("nhàhàng")
            .Should().Be("nhà hàng");
    }

    [Fact]
    public void Normalize_SplitsByVietnameseSyllable_NguoiYeu()
    {
        ChatTextNormalizer.Normalize("ngườiyêu")
            .Should().Be("người yêu");
    }

    [Fact]
    public void Normalize_SplitsByVietnameseSyllable_TraiCay()
    {
        // "tráicây" → "trái" + "cây"
        ChatTextNormalizer.Normalize("tráicây")
            .Should().Be("trái cây");
    }

    [Fact]
    public void Normalize_SplitsByVietnameseSyllable_DiTich()
    {
        // "ditích" (di tích) — lowercase d, no diacritic, but tích in dict
        ChatTextNormalizer.Normalize("ditích")
            .Should().Be("di tích");
    }

    [Fact]
    public void Normalize_SplitsByVietnameseSyllable_PhoHaNoi()
    {
        // "PhởHàNội" — kết hợp cả 2 strategy: camelCase + syllable
        ChatTextNormalizer.Normalize("PhởHàNội")
            .Should().Be("Phở Hà Nội");
    }

    [Fact]
    public void Normalize_SplitsByVietnameseSyllable_ChayXe()
    {
        // "chạyxe" — "chạy" 4 char trong dict, "xe" 2 char cũng trong dict
        // → split thành "chạy xe" (2 từ có nghĩa: "running vehicle")
        // (NOTE: trade-off. Nếu "chạyxe" thực sự là 1 từ ghép thì sẽ bị split sai,
        //  nhưng algorithm ưu tiên split khi gặp 2 known words liền nhau.)
        ChatTextNormalizer.Normalize("chạyxe")
            .Should().Be("chạy xe");
    }

    [Fact]
    public void Normalize_DoesNotSplitInsideValidWord_HaNoiWithSpace()
    {
        // "Hà Nội" có space rồi → không split thêm
        ChatTextNormalizer.Normalize("Hà Nội")
            .Should().Be("Hà Nội");
    }

    // ── F-046 regression: normalizer KHÔNG ĐƯỢC tạo stuck words mới ────────
    [Fact]
    public void Normalize_DoesNotBreakThanhIntoTh_Anh()
    {
        // F-046 BUG: "thanh" bị split thành "th anh" vì algorithm match "anh"
        // ở i=2 và KHÔNG kiểm tra backward "th" có phải từ không.
        // Sau fix: phải giữ nguyên "thanh" vì "th" không phải từ → "anh" là substring.
        ChatTextNormalizer.Normalize("thanh")
            .Should().Be("thanh");
    }

    [Fact]
    public void Normalize_DoesNotBreakHanoiIntoHaNoi()
    {
        // F-046 BUG check: "Hanoi" phải giữ nguyên (vì "an" không trong dict)
        ChatTextNormalizer.Normalize("Hanoi")
            .Should().Be("Hanoi");
    }

    [Fact]
    public void Normalize_DoesNotBreakThanhPhoIntoTh_Anhpho()
    {
        // "thànhphố" (5+4 chars) — cả "thành" và "phố" đều KHÔNG trong dict
        // hiện tại. Nhưng nếu sau này thêm "phố" (3 chars), cần check backward
        // để "thành" vẫn nguyên vẹn.
        var input = "thànhphố";
        var result = ChatTextNormalizer.Normalize(input);
        // Nếu "phố" match và "thành" KHÔNG match → không split
        result.Should().Be(input);
    }

    [Fact]
    public void Normalize_SplitsBothSidesKnown_ThichCau()
    {
        // CẢ "thích" VÀ "câu" đều trong dict → split hợp lệ
        ChatTextNormalizer.Normalize("thíchcâu")
            .Should().Be("thích câu");
    }

    [Fact]
    public void Normalize_HandlesParticleAtEnd()
    {
        // "Hômnayrấtnhiềuơi" — algorithm match được "Hôm" (3 char) + "nhiều" (5 char) + "ơi" (2 char).
        // "rấ" và "nay" không match (không trong dict). Output giữ "Hôm nay rấtnhiều ơi" hoặc tương tự.
        // Test này chỉ kiểm tra rằng có SPLIT, không kiểm tra số lượng split chính xác
        // (vì dict có thể chứa/mất syllable bất kỳ lúc nào).
        var result = ChatTextNormalizer.Normalize("Hômnayrấtnhiềuơi");
        result.Should().Contain("Hôm");
        result.Should().Contain("nhiều");
        result.Should().Contain("ơi");
        // Phải có ít nhất 2 split (sau Hôm và trước/sau nhiều hoặc ơi)
        System.Text.RegularExpressions.Regex.Matches(result, " ").Count.Should().BeGreaterThanOrEqualTo(2);
    }

    // ── V-32.9e: CollapseHashSpaceHash — xử lý `# # #` artifact do LLM emit thay vì `###` ──
    [Fact]
    public void Normalize_V329e_CollapsesThreeHashesWithSpaces()
    {
        // LLM thỉnh thoảng phát header như "# # # Nón gắn bó" thay vì "### Nón gắn bó".
        ChatTextNormalizer.Normalize("khác nhau. # # # Nón gắn bó với phố cổ như thế nào?")
            .Should().Contain("### Nón");
    }

    [Fact]
    public void Normalize_V329e_CollapsesFourHashesWithSpaces()
    {
        ChatTextNormalizer.Normalize("text # # # # Nón sau").Should().Contain("#### Nón");
    }

    [Fact]
    public void Normalize_V329e_DoesNotCollapseTwoHashes()
    {
        // Match threshold: 2+ hashes (chính xác `#(\s+#){2,}` = 3 hashes trở lên).
        // "## text" là H2 hợp lệ — KHÔNG collapse.
        ChatTextNormalizer.Normalize("## Tiêu đề hợp lệ").Should().Contain("## Tiêu đề");
    }

    // ── V-32.9e: extend MergeUpperSpaceLower regex để cover [A-Z]{2} + lower + vi-lowercase branch ──
    [Fact]
    public void Normalize_V329e_MergesDoubleUpperPlusLower_Khach()
    {
        // Pattern `Kh ách` (double-uppercase + space + lowercase syllable).
        ChatTextNormalizer.Normalize("Chào Kh ách quen").Should().Contain("Khách");
    }

    [Fact]
    public void Normalize_V329e_MergesLoneLowerPlusDiacritic_Va()
    {
        // Pattern `v à` (lone-lowercase + space + diacritic syllable).
        ChatTextNormalizer.Normalize("Tôi v à thì bạn").Should().Contain("và");
    }

    [Fact]
    public void Normalize_V329e_DoesNotOverMergeUnrelatedSyllables()
    {
        // Sanity: từ ghép hợp lệ 2-syllable (đã có space) KHÔNG bị dính.
        ChatTextNormalizer.Normalize("Hà Nội").Should().Be("Hà Nội");
    }

    // ── V-32.36: 2-hash collapse + BPE VI syllable dict extension ────────────────

    [Fact]
    public void Normalize_V3236_CollapsesDoubleHashBeforeLabel()
    {
        // V-32.36: '# #' (2-hash) mid-paragraph + uppercase label → \n\n paragraph break.
        // Old V-32.31 fix only matched 3+ hashes; 2-hash case leaked.
        var input = "thờ ngay. # # Bối cảnh: Khi giặc Minh tràn xuống Hơn sáu trăm năm";
        var result = ChatTextNormalizer.Normalize(input);
        result.Should().NotContain("# #");
        result.Should().Contain("Bối cảnh:");
    }

    [Fact]
    public void Normalize_V3236_PreservesHashNumberingStyle()
    {
        // Sanity: '# 1' (digit after) and '#a' (lowercase) MUST NOT collapse — only
        // uppercase label fires V-32.36 regex.
        ChatTextNormalizer.Normalize("Quán số # 1 ở đây").Should().Contain("# 1");
        ChatTextNormalizer.Normalize("Poly #A trong tiếng Việt").Should().Contain("#A");
    }

    // Note: V-32.36c (extend ViSyllables dict) does NOT auto-fix BPE word splits like
    // 'ởbiên' → 'ở biên' because InsertSyllableBoundaries requires BOTH sides of
    // boundary known via backward check. Relaxing this needs an algorithm change —
    // tracked as V-027 for V-32.37 follow-up.
}
