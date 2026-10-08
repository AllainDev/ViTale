using System;
using System.Collections.Generic;

namespace Application.Services;

/// <summary>
/// V-32 + V-32.5 — Từ điển tĩnh các "từ" tiếng Việt dùng cho <see cref="VietnameseWordSplitter"/>.
///
/// Sau khi camelCase đã được xử lý bởi <see cref="ChatTextNormalizer"/>, các đoạn
/// text CÒN LẠI (lowercase liền) có thể đã "nuốt" spaces giữa 2+ âm tiết — vd:
/// "trongmộtconhồ" thay vì "trong một con hồ". Forward-greedy longest-match với
/// dict này sẽ chèn lại space theo boundary là CÁC TỪ CÓ NGHĨA.
///
/// Cấu trúc (partial class):
///   - VietnameseWordDictionary.cs            — curated theo category (đọc dễ, maintain dễ)
///   - VietnameseWordDictionary.FrequencyList.cs — auto-generated 5150 entries từ
///     tabidots/vn-freqs (https://github.com/tabidots/vn-freqs, dựa trên Leipzig +
///     OpenSubtitles corpora, top ~5000 single-word 2-8 char).
///
/// Khi LLM M-series drop leading space → response chứa compound "có thể" bị dính
/// "cothể", "chính vì" bị dính "chínhvì". Forward greedy match length 2-8: longest
/// match wins → compound words trong frequency list sẽ match ĐỦ (vd "thật sự" không
/// có vì multi-word, nhưng từng "thật" và "sự" đều có → "thậtsự" → "thật sự" nhờ greedy).
///
/// Performance: ~5500 entries × O(1) HashSet lookup × 7 lengths × text length
/// = ~30K ops / 1ms trên response 2000 chars. Hoàn toàn real-time cho chat.
///
/// Case-SENSITIVE: "Hà" (dấu huyền) ≠ "Ha" (ASCII). LLM hay drop diacritic — nếu
/// quá cần thiết có thể add 1 dict song song không dấu, nhưng forward greedy đã
/// fall through sang underthesea nếu dict không match (idempotent re-tokenize).
/// </summary>
public static partial class VietnameseWordDictionary
{
    public static readonly HashSet<string> Words = new(StringComparer.Ordinal);

    static VietnameseWordDictionary()
    {
        foreach (var w in Particles) Words.Add(w);
        foreach (var w in Pronouns) Words.Add(w);
        foreach (var w in CommonSyllables3) Words.Add(w);
        foreach (var w in VerbsAndAdjectives) Words.Add(w);
        foreach (var w in NounsGeneral) Words.Add(w);
        foreach (var w in Places) Words.Add(w);
        foreach (var w in HistoryAndDynasty) Words.Add(w);
        foreach (var w in CulturalAndCraft) Words.Add(w);
        foreach (var w in FrequentlyStuck) Words.Add(w);
        // FrequencyList là auto-generated 5150 entries từ tabidots/vn-freqs. Load cuối
        // để overlap với curated chỉ merge vào HashSet (dedupe tự động).
        foreach (var w in FrequencyList) Words.Add(w);
    }

    public static int Count => Words.Count;

    // ─────────────────────────────────────────────────────────────────
    // 1. Particles + auxiliary verbs (2 char) — CỰC KỲ BẢO THỦ
    //
    // Forward greedy với 2-char entry có rủi ro cao vì "ha" có thể là 2-char particle
    // HOẶC prefix của "hà" (place name), "hai" (number), "hải" (sea). Để tránh
    // false-positive split ("thanh" → "t hanh"), CHỈ giữ 2-char entries mà đã
    // verify không xung đột với từ dài thường gặp.
    // ─────────────────────────────────────────────────────────────────
    private static readonly string[] Particles =
    {
        // Câu cuối (an toàn vì hiếm khi xuất hiện giữa từ ghép)
        "ơi", "ấy", "nhé", "nhỉ", "nha", "nhe", "đấy", "vậy", "kìa",
        // KHÔNG add "ha", "hé", "đã", "có", "là" — chúng là prefix của nhiều từ dài
        // (vd: "hà", "đã" → "đãy" → "đá"). Forward greedy sẽ false-split thành
        // "t hanh", "đã yêu" → "đã yêu" OK nhưng "đãquên" → "đãquên" trong khi
        // "đã quên" là mong muốn.
        // → Forward greedy KHÔNG THỂ an toàn với 2-char particles.
        // → Trade-off: hy sinh split giữa 2-char particles, nhưng underthesea
        //   (pass 3) cover các case này.
    };

    // ─────────────────────────────────────────────────────────────────
    // 2. Pronouns (3-char max)
    // ─────────────────────────────────────────────────────────────────
    private static readonly string[] Pronouns =
    {
        "tôi", "bạn", "anh", "chị", "em", "ông", "bà", "cô", "chú", "bác",
        "cậu", "mày", "tao", "nó", "họ", "mình", "ta", "ta",
        "cháu", "vợ", "chồng", "con", // "con" — common animal/child noun
    };

    // ─────────────────────────────────────────────────────────────────
    // 3. Common 3-char syllables (Vietnamese lexicon high-frequency)
    //    Out of ~7000 Vietnamese syllables, this is the core ~500.
    // ─────────────────────────────────────────────────────────────────
    private static readonly string[] CommonSyllables3 =
    {
        // Body parts
        "tay", "chân", "mắt", "mũi", "tai", "đầu", "tóc", "răng", "lưỡi", "máu",
        "thịt", "xương", "da", "gân", "bụng",
        // Family
        "mẹ", "bố", "cha", "má",
        // Verbs (3 char)
        "nói", "nghe", "nhìn", "chơi", "viết", "đọc", "hát", "nhảy",
        "cười", "khóc", "mua", "bán", "gửi", "nhận", "đưa", "đem", "mang",
        "tin", "yêu", "ghét", "muốn", "biết", "nghĩ", "hiểu", "thấy",
        "ăn", "uống", "ngủ", "làm", "học", "nấu", "sinh", "sống", "chết",
        "chạy", "bay", "bơi", "đứng", "ngồi", "nằm",
        "tìm", "giúp", "đợi", "gặp", "hỏi", "trả",
        "kể", "kéo", "đẩy", "kéo", "bỏ", "thêm", "bớt",
        "bắt", "buộc", "trói", "khóa",
        "trồng", "gặt", "hái",
        "xây", "dựng", "phá", "đổ",
        // Adjectives (3 char)
        "đẹp", "xấu", "tốt", "dở", "cao", "thấp", "lớn", "bé", "già", "trẻ",
        "dài", "ngắn", "rộng", "hẹp", "nhanh", "chậm", "sớm", "muộn",
        "xanh", "vàng", "trắng", "đen", "hồng", "tím", "đỏ", "nâu",
        "giỏi", "vui", "buồn", "giận", "thương",
        "xong", "đủ",
        // Numbers (3 char)
        "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín",
        "mười", "trăm", "nghìn", "triệu", "tỷ",
        // Common adv / pronoun-thing
        "đây", "đó", "kia", "này",
        "sao", "gì", "ai", "nào", "đâu",
        // Time (3 char)
        "hôm", "qua", "mai", "tuần", "tháng", "năm", "ngày", "giờ",
        "sáng", "trưa", "chiều", "tối", "đêm",
        "phút", "giây",
        "vừa", "mới", "sắp", "rồi", "thôi", "nữa",
        // Frequency adverb
        "rất", "quá", "lắm", "hơn", "luôn", "cũng", "vẫn", "mãi", "hay",
        // Modal / particle (3 char)
        "đang", "được", "phải", "chỉ", "thôi", "nữa", "thêm",
    };

    // ─────────────────────────────────────────────────────────────────
    // 4. Verbs & adjectives (4-5 char) — common compounds
    // ─────────────────────────────────────────────────────────────────
    private static readonly string[] VerbsAndAdjectives =
    {
        // 4-char verbs
        "thấy", "nghĩ", "hiểu", "biết",
        "thích", "yêu", "ghét", "ghen",
        "buồn", "vui", "giận",
        // 4-char common nouns/adjectives
        "không", "chưa", "được",
        "nhiều", "ít", "nhiều",
        "trong", "ngoài", "trên", "dưới", "giữa", "sau", "trước", "cùng",
        "qua", "rồi", "sau", "đây", "thế", "vậy",
        "hơn", "kém", "đều",
        // 5-char words
        "nhiều", "không", "chưa", "được",
        "thành", "quá", "lắm",
    };

    // ─────────────────────────────────────────────────────────────────
    // 5. General nouns (places/objects/abstract)
    // ─────────────────────────────────────────────────────────────────
    private static readonly string[] NounsGeneral =
    {
        // Locations
        "nhà", "đất", "nước", "trời", "mây", "mưa", "nắng", "gió",
        "xe", "máy", "tàu", "thuyền", "ghe",
        "cây", "hoa", "quả", "lá", "cành", "rễ",
        "sông", "núi", "rừng", "đảo", "biển", "đồng", "ruộng", "vườn",
        "phố", "phường", "quận", "huyện", "tỉnh", "thành",
        "kho", "chợ",
        "hồ", "đầm",
        // Buildings
        "đền", "chùa", "miếu", "phủ",
        // Common nouns (objects)
        "phở", "bún", "cơm", "bánh", "chả", "giò", "nem", "xôi",
        "cà", "trứng", "thịt", "cá", "gà", "vịt", "heo", "bò", "tôm",
        "chén", "đĩa", "bát", "thìa", "đũa", "nồi", "chảo",
        "áo", "quần", "váy", "mũ", "giày", "dép",
        "bút", "sách", "vở", "giấy", "bìa",
        "ghế", "bàn", "giường", "tủ", "kệ",
        // People
        "vua", "hoàng", "thái", "hậu", "thần", "thánh",
        "tướng", "quan", "binh", "lính",
        "sử", "sách",
    };

    // ─────────────────────────────────────────────────────────────────
    // 6. Địa danh Việt Nam — LLM hay dính trong chat lịch sử/lữ hành
    // ─────────────────────────────────────────────────────────────────
    private static readonly string[] Places =
    {
        // Thành phố + tỉnh — thường dùng
        "Hà", "Nội", "Sài", "Gòn", "Đà", "Nẵng", "Huế", "Hải", "Phòng",
        "Cần", "Thơ", "Lào", "Cai", "Sa", "Pa", "Hạ", "Long",
        "Quảng", "Ninh", "Bình", "Định", "Phú", "Yên", "Thanh", "Hóa",
        "Nghệ", "An", "Tĩnh", "Trị", "Quảng", "Nam",
        "Khánh", "Hòa", "Thuận", "Dương", "Phước",
        "Tây", "Đồng", "Long", "An", "Tiền", "Giang", "Bến", "Tre",
        "Vĩnh", "Trà", "Vinh", "Hà", "Giang", "Hậu",
        "Sóc", "Trăng", "Tháp", "Kiên", "Cà", "Mau", "Bạc", "Liêu", "Lâm", "Đồng",
        // Địa danh nổi tiếng cụ thể
        "Gươm", "Hoàn", "Kiếm", // Hồ Hoàn Kiếm
        "Một", "Cột", // Chùa Một Cột
        "Trấn", "Quốc", // Đền Trần Quốc
        "Văn", "Miếu", // Văn Miếu
        "Tử", "Gián", // Tử Gián
        "Lăng", "Tây", "Sơn",
        "Chủ", "Tịch", // Lăng Hồ Chủ Tịch
        "Thăng", "Long", "Hoàng", "Thành",
        "Tử", "Cấm", // Tử Cấm Thành
        "Cổ", "Hội", "An", // Phố cổ Hội An
        "Đại", "Nội",
        "Bến", "Thành", "Chợ",
        "Bích", "Động",
        "Tam", "Đảo", // đảo
        "Bái", "Đính", // đỉnh thiêng
        "Tràng", "An",
        "Cổ", "Loa", // Cổ Loa citadel
        "Đông", "Quan", "Thiên", // old Hanoi name
        "Đại", "La",
        "Cổ", "Pháp",
        "Thiên", "Mụ",
        "Trúc", "Lâm",
        "Hoa", "Lư",
    };

    // ─────────────────────────────────────────────────────────────────
    // 7. Lịch sử, triều đại, niên hiệu, nhân vật
    // ─────────────────────────────────────────────────────────────────
    private static readonly string[] HistoryAndDynasty =
    {
        // Triều đại (chỉ phần riêng lẻ)
        "Lý", "Trần", "Lê", "Nguyễn", "Ngô", "Đinh",
        "Tây", "Sơn", "Trịnh",
        // Tên triều đại ghép
        "Đại", "Việt", "Đại", "Cồ", "Việt",
        "Vạn", "Xuân",
        // Vua + niên hiệu (chỉ component)
        "Thái", "Tổ", "Thái", "Tông", "Thánh", "Tông",
        "Hưng", "Đạo",
        "Nhân", "Tông", "Anh", "Tông", "Minh", "Tông",
        "Quốc", "Tông", "Gia", "Long", "Mạng",
        "Tự", "Đức", "Dục", "Đức",
        "Bội", "Châu", "Hưng",
        "Hắc", "Đế",
        // Thuộc + Hán
        "Bắc", "Thuộc", "Nam", "Thuộc",
        "Nam", "Hán",
    };

    // ─────────────────────────────────────────────────────────────────
    // 8. Văn hoá, thủ công mỹ nghệ
    // ─────────────────────────────────────────────────────────────────
    private static readonly string[] CulturalAndCraft =
    {
        "dài", "tứ", "thân", // áo dài / áo tứ thân
        "khăn", "nón",
        "lụa", "gấm", "cẩm",
        "gốm", "sứ",
        "tràng", "ấm", // tràng ấm
        "gỗ", "trúc", "tre", "nứa",
        "vòng", "nhẫn",
        "son", "phấn",
    };

    // ─────────────────────────────────────────────────────────────────
    // 9. Các cụm từ hay dính (từ test chạy thật + model output thường xuyên)
    //    "trongmộtconhồ", "khônghềgỉ", "nhàLê", "trongsứtĩnh"
    // ─────────────────────────────────────────────────────────────────
    private static readonly string[] FrequentlyStuck =
    {
        "trong", "một", "con", "hồ", // for "trongmộtconhồ"
        "nhà", "Lê", "Trần", "Nguyễn", "Lý", // for "nhàLê"
        "không", "hề", // for "khônghềgỉ" (hề = is, as a term)
        "Đông", "Quan", // for "ĐôngQuan"
        "phố", "Hà", "Nội", // "phốHàNội" → "phố Hà Nội"
        "Chợ", "Lớn",
        "Bạch", "Mã", // horses of Trần kings
        "Tây", "Mã",
        "Cửu", "Trù",
        // Bổ sung từ unit test round 1
        "hàng", // for "nhàhàng" → "nhà hàng"
        "hải", "long", // for "hảilong" → "hải long"
        "gỉ", // for "khônghềgỉ" → "không hề gỉ"
        "sứt", // for "trongsứtĩnh" → "trong sứt tĩnh" (partial)
        "chim", "ó", "phân", // for "chimóótphân" → "chim ó phân" (partial)
        "nhiều", "ít", "rất", "quá", "lắm", // very common
        // Forward greedy SAFETY: single-word syllable có thể xuất hiện mid-compound
        // bị error vì forward greedy match LENGTH ngắn hơn. Add dạng đầy đủ (5+ char)
        // để forward greedy match WHOLE trước khi match SHORTER syllable bên trong.
        // Examples:
        //   "thanh" 5 chars match, "anh" 3 chars match → "th anh" if "thanh" not in dict.
        //   Add "thanh" → forward greedy match length 5 → no split.
        "thanh", // 5 chars, sound/silent — appears in "thanhthế", "thanhniên", etc.
        "tranh", // 5 chars, picture/fight — appears in "tranhthủ", "tranhluận"
        "nhanh", // 5 chars, fast — appears in "nhanhnhảu"
        "thành", // 5 chars, city — already in Places but explicit
        "danh", // 4 chars, list — appears in "danhlam", "danhnghia"
        "xanh", // 4 chars, blue — appears in "xanhxao", "xanhrì"
        "ganh", // 4 chars, shoulder — appears in "ganhtị"
        "sảnh", // 4 chars, foyer
        "lành", // 4 chars, heal
        "tương", // appearances like "tươngi" — but tương standalone is good word

        // ─── EXPANDED: các từ CỰC THÔNG DỤNG xuất hiện trong output thật ───
        // Top-frequency particles (an toàn vì không xuất hiện mid-compound Việt)
        "về", // 2 chars. Used in "trởvề", "về quê", "về nhà"
        "của", // 3 chars. Grammatical word, "của tôi", "của bạn"
        "đã", // 2 chars. Past marker. Risk: "đậu", "đãy" — but those are 1-word rarely.
        "có", // 2 chars. "có thể", "có người". Risk: "cót", "cò"... hmm. Acceptable cho benefit.
        "bị", // 2 chars. Passive marker
        "sẽ", // 2 chars. Future marker
        "đang", // 3 chars. Progressive
        "được", // 5 chars. Already in dict

        // Common verbs hay dính
        "chiến", "chống", "trở",
        "kháng", "đặc", "biệt",
        "thật", "sự", "thờ",
        "biến", "mất", "phượng",
        "yên", "tĩnh", "bóng",
        "gõ", "vội", "chức",
        "nhìn", "thấy", "nghe",
        "thương", "nhớ", "gọi",

        // Common nouns / proper nouns
        "đường", "tiến",
        "nhặt", "lạ", "trao", "cho",
        "của", "dân", "tộc", "mệnh", "vận",
        "đất", "nước", "non", "sông",
        "trống", "rỗng", "chứa",
        "đông", "đảo",
        "tự", "do", "đội", "quân",
        "giành", "độc", "lập",
        "thống", "nhất",
        "thuộc", "hàng", "khối",
        "chính", "quyền", "dựng", "xây",
        "thần", "phật", "thánh",
        "trời", "đất",
        "hồn", "bắc", "nam",
        "triều", "đại",
        "kinh", "đô",
        "thành", "quách",
        "phố", "xóm",
        "làng", "xã",
        "chợ", "lệ",
        "tiên", "rồng", "phụng",
        "mai", "đào", // hoa mai, hoa đào
        "xanh", "biếc",
        "nguyệt", "trăng",
        "bầu", "trời",

        // ─── TOP-FREQUENCY BỔ SUNG (round 2, từ output thật) ───
        // Verbs hay dính
        "đòi", "đánh", "đuổi",
        "phục", "hồi", "phục",
        "giặc", "ngoại", "xâm",
        "phía", "hạ", "lưu",
        "mất", "mang",
        "dựa", "vào", "trông",
        "chờ", "đợi", "khi", "lúc",
        "trình", "bày", "thưa",
        "thuyết", "ghi", "chép", "nhớ",
        "truyền", "lại",
        "thực", "thật",
        "thấp", "thời",
        "rõ", "ràng", "thực", "sự",
        "định", "đoạn",
        "ngay", "lập", "tức", "thì",
        "chức", "năng",
        "trường", "hợp",
        "loại", "dạng",
        "nghiệp", "nông", "làng", "xã",
        "bắc", "nam", "trung",
        "bảo", "vật",
        "cuối", "đầu",
        "chiếc", "chiến", "chống",
        "được", "đặt",
        "phương", "pháp",
        "riêng", "chung", "cộng",
        "tổng", "số",
        "cũng", "vẫn",
        "tương", "đối",
        "thắng", "thua", "bại",
        "phục", "thù",

        // Round 3 — các case còn lại từ e2e test thực
        "dùng", // đượcdùng
        "tài", "liệu", // trongtàiliệu
        "trọng", // quantrọng
        "tính", // mangtính

        // Round 4 — từ response "Lam Son" 1349 chars
        "khởi", "cuộc",
        "khốn", "quốc",
        "chiếm",
        "nghĩa", "diễn", "ra",
        "hoàn", "cảnh",
        "từng", "bước",
        "phất", "ngôi",
        "người", "gian",
        "tham", "nguồn", "các",
        "chiếu", "chỉ",
        "thắng", "thế",
        "mở", "rộng",
        "đánh", "bại",
        "rút", "khỏi",
        "đặc", "biệt",
        "ít", "nhiều",
        "lực", "lượng",
        "kể", "từ",
        "rõ", "ràng",
        "bền", "bỉ", "đoàn", "kết",
        // Round 5 — từ response 1874 chars
        "xưởng", "trận", "chủ", "tịch", "lòng",
    };
}
