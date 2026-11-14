using Application.DTOs;
using Application.Interfaces.Services;
using Application.Services;
using Domain.Entities;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Infrastructure.Persistence;

namespace Infrastructure.Services;

/// <summary>
/// Tìm kiếm KB Hà Nội bằng Postgres FTS, chấm điểm kiểu IDF (V-041).
/// <c>f_unaccent_immutable</c> giúp "hoan kiem" khớp "Hoàn Kiếm".
///
/// <para>Điểm một row = Σ trọng số × IDF của từng term khớp, với term = token (×1) và cặp
/// token liền kề (×2, phrase <c>a &lt;-&gt; b</c>). Term khớp trong question/keywords được ×3.
/// Từ phổ biến ("mở", "cửa", "quán") có IDF thấp nên không lấn át tên riêng hiếm
/// ("Lăng Bác", "Hồ Gươm"). Row dưới <see cref="MinScore"/> bị loại để LLM không bịa
/// từ chunk lạc đề. Bản cũ (ts_rank + ngưỡng 0.05) trả 0 row khi câu hỏi có nhiều từ đệm.</para>
/// </summary>
public class HanoiKnowledgeService : IHanoiKnowledgeService
{
    private readonly ApplicationDbContext _db;

    /// <summary>
    /// Vietnamese stop-words (matched sau khi lowercase, KHÔNG unaccent — vì
    /// các từ dừng thường đã là ASCII: cho/tôi/là/gì/của…). Từ có dấu hiếm gặp
    /// trong nhóm này nên không cần xử lý phức tạp.
    /// </summary>
    private static readonly HashSet<string> ViStopWords =
        new(StringComparer.OrdinalIgnoreCase)
        {
            // đại từ + xưng hô
            "tôi", "mình", "bạn", "em", "anh", "chị", "ông", "bà", "cô", "cậu", "chú",
            "ta", "nó", "họ", "chúng", "chúng ta", "chúng mình", "chúng tôi",
            // câu hỏi
            "gì", "nào", "sao", "thế", "thì", "đâu", "ai", "làm sao",
            // trợ động từ + tình thái
            "có", "không", "đã", "được", "sẽ", "đang", "rồi", "vẫn", "còn", "chưa",
            "nên", "phải", "cần", "muốn", "được", "bị",
            // giới từ + chỉ phương
            "và", "hay", "với", "mà", "như", "nếu", "vì", "bởi", "do",
            "ở", "tại", "trong", "ngoài", "trên", "dưới", "giữa", "sang",
            "ra", "vào", "lên", "xuống", "đi", "đến", "từ", "về", "theo",
            // chỉ định + lượng từ
            "này", "đó", "đây", "kia", "ấy", "vậy", "đấy", "thế",
            "một", "những", "các", "mọi", "mỗi", "cả", "đều",
            "chỉ", "riêng", "chung",
            // trạng từ phổ biến
            "cũng", "nữa", "thêm", "đã", "còn", "mới", "vừa", "rất", "quá",
            "đều", "cứ", "thường",
            // khác
            "nhé", "ạ", "nha", "ha", "à", "ừ", "dạ", "vâng",
        };

    public HanoiKnowledgeService(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Điểm tối thiểu: ≈ một term khớp trong keywords/question mà chỉ ~7% row chứa.
    /// Chọn qua eval 33 câu (scripts tạm, xem V-041): 7 lọt "Ai là tổng thống Mỹ?", 8 làm rơi
    /// "Is the Mausoleum open on Monday?".
    /// </summary>
    internal const double MinScore = 7.5;

    /// <summary>
    /// Corpus nhỏ hơn mức này thì IDF vô nghĩa (mọi term đều "hiếm" hoặc đều "phổ biến")
    /// ⇒ bỏ ngưỡng, trả mọi row khớp.
    /// </summary>
    internal const int MinCorpusForThreshold = 20;

    /// <summary>Từ đệm trong câu hỏi, không mang chủ đề (V-041).</summary>
    private static readonly HashSet<string> ViFillerWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "kể", "chuyện", "nghe", "ngắn", "gọn", "thôi", "liệt", "kê", "giới", "thiệu", "hãy", "giúp",
        "xin", "hỏi", "nói", "tóm", "tắt", "nhất", "cho", "biết", "khi", "hôm", "nay",
    };

    /// <summary>Cụm chỉ ý "kể chuyện", không mang chủ đề. Hiếm trong corpus ⇒ idf cao, lại nằm sẵn trong câu hỏi mẫu
    /// "Kể sự tích Chùa Một Cột" ⇒ "sự tích Hồ Gươm" từng ra Chùa Một Cột, Đền Bạch Mã, còn Hồ Gươm hạng 5 (bị cắt top 3).
    /// Ý kể chuyện đã được cộng điểm riêng qua <see cref="QueryIntent.IsStory"/>.</summary>
    private static readonly Regex ViStoryPhrases = new(@"sự\s+tích|truyền\s+thuyết|huyền\s+thoại|câu\s+chuyện",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly HashSet<string> EnStopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "a", "an", "of", "in", "on", "at", "to", "for", "is", "are", "was", "what", "where",
        "when", "how", "who", "which", "tell", "me", "about", "please", "can", "you", "i", "my",
        "do", "does", "some", "any", "and", "or", "with",
        "open", "opens", "opening", "hours", "hour", "time", "today", "tonight", "now", "best", "good", "should",
        "monday", "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday",
    };

    /// <summary>
    /// V-32.9f: Exact-topic lookup for V-32.9 accessory hot-zones. Bypasses
    /// FTS search — matches `topic` exactly and `language = {language}` exactly,
    /// returning at most one row (active rows only).
    /// </summary>
    public async Task<HanoiKnowledgeChunk?> GetByTopicAsync(
        string topic, string language, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(topic) || string.IsNullOrWhiteSpace(language))
            return null;

        var entity = await _db.HanoiKnowledges
            .Where(h => h.IsActive && h.Topic == topic && h.Language == language)
            .OrderByDescending(h => h.Id) // ưu tiên row mới nhất nếu duplicate
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);

        return entity is null ? null : ToChunk(entity);
    }

    public async Task<IReadOnlyList<HanoiKnowledgeChunk>> GetPlacesAsync(
        string language, CancellationToken ct = default)
    {
        // ponytail: tải cả ~1.600 quán (bài KB + danh bạ OSM) mỗi câu hỏi ăn uống — vài ms; chục nghìn quán thì lọc khoảng cách bằng PostGIS.
        var rows = await _db.HanoiKnowledges
            .Where(h => h.IsActive && h.Category == "food" && h.Language == language
                        && h.Latitude != null && h.Longitude != null)
            .AsNoTracking()
            .ToListAsync(ct);
        // Danh bạ đã bỏ trùng với bài KB lúc nhập (mm-out/tools/osm_import.py).
        var directory = await _db.FoodPlaces
            .Where(p => p.IsActive)
            .AsNoTracking()
            .ToListAsync(ct);
        return MapRows(rows).Concat(directory.Select(p => ToChunk(p, language))).ToList();
    }

    /// <summary>Quán danh bạ ⇒ chunk ngắn: loại quán + món, không có bài.</summary>
    private static HanoiKnowledgeChunk ToChunk(FoodPlace p, string language)
    {
        var en = language == "en";
        var kind = p.Kind switch
        {
            "cafe" => en ? "Café" : "Quán cà phê",
            "fast_food" => en ? "Fast food / street food" : "Quán ăn nhanh / ăn vặt",
            "bar" => en ? "Bar" : "Quán bar",
            "pub" => en ? "Pub / beer place" : "Quán bia / pub",
            "ice_cream" => en ? "Ice cream shop" : "Quán kem",
            "food_court" => en ? "Food court" : "Khu ẩm thực",
            _ => en ? "Restaurant" : "Quán ăn / nhà hàng",
        };
        var answer = en
            ? $"{kind} listed on OpenStreetMap; no review in the KB, so name only the dishes listed."
            : $"{kind} trong danh bạ OpenStreetMap; KB không có bài giới thiệu nên chỉ nói các món được liệt kê.";
        return new HanoiKnowledgeChunk($"{p.Name} – {p.Address}", p.Name, answer, HanoiKnowledgeChunk.OsmSource, "food",
            Latitude: p.Latitude, Longitude: p.Longitude, OpeningHours: p.OpeningHours, Dishes: p.Dishes);
    }

    public async Task<IReadOnlyList<HanoiKnowledgeChunk>> SearchAsync(
        string query, string language, int topK = 3,
        string? category = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query)) return Array.Empty<HanoiKnowledgeChunk>();
        if (topK <= 0) return Array.Empty<HanoiKnowledgeChunk>();

        var tokens = Tokenize(query, language);
        if (tokens.Count == 0) return Array.Empty<HanoiKnowledgeChunk>();

        // Term: token đơn (×1) + cặp liền kề (×2). phraseto_tsquery an toàn với mọi ký tự
        // (không cần escape như to_tsquery) và biến "a b" thành "a <-> b".
        var terms = new List<string>(tokens);
        var weights = Enumerable.Repeat(1.0, tokens.Count).ToList();
        for (var i = 0; i + 1 < tokens.Count; i++)
        {
            terms.Add(tokens[i] + " " + tokens[i + 1]);
            weights.Add(2.0);
        }

        // IDF tính trên toàn corpus của ngôn ngữ (bỏ qua filter category) cho ổn định;
        // công thức Lucene ln(1 + (N − df + 0.5)/(df + 0.5)) luôn > 0.
        // ponytail: đếm df bằng quét bảng mỗi query — ổn với vài trăm row; nghìn row trở lên
        // thì cache df hoặc dùng GIN index + ts_stat.
        const string sql = """
            WITH corpus AS (
                SELECT id, category, search_vector,
                       to_tsvector('simple', f_unaccent_immutable(coalesce(question, '') || ' ' || coalesce(keywords, ''))) AS head
                FROM hanoi_knowledge
                WHERE is_active = true AND language = {0} AND (ends_on IS NULL OR ends_on >= {8})
            ),
            n AS (SELECT count(*)::float8 AS n FROM corpus),
            terms AS (
                SELECT u.ord, u.w, phraseto_tsquery('simple', f_unaccent_immutable(u.t)) AS tq
                FROM unnest({2}::text[], {3}::float8[]) WITH ORDINALITY AS u(t, w, ord)
            ),
            idf AS (
                SELECT t.ord, t.w, t.tq,
                       ln(1 + ((SELECT n FROM n) - count(c.id) + 0.5) / (count(c.id) + 0.5)) AS idf
                FROM terms t LEFT JOIN corpus c ON c.search_vector @@ t.tq
                GROUP BY t.ord, t.w, t.tq
            ),
            scored AS (
                SELECT c.id,
                       sum(i.w * i.idf * CASE WHEN c.head @@ i.tq THEN 3 ELSE 1 END) AS score,
                       sum(i.w * i.idf * ts_rank(c.search_vector, i.tq)) AS tiebreak
                FROM corpus c JOIN idf i ON c.search_vector @@ i.tq
                WHERE {1}::text IS NULL OR c.category = {1}
                GROUP BY c.id
            )
            SELECT h.* FROM hanoi_knowledge h JOIN scored s ON s.id = h.id
            WHERE s.score >= {4} OR (SELECT n FROM n) < {5}
            ORDER BY s.score * CASE WHEN h.category = 'event' AND NOT {9} THEN 0.5 ELSE 1 END
                     + CASE WHEN {6} AND h.category IN ('history', 'culture') THEN 3 ELSE 0 END
                     + CASE WHEN {9} AND h.category = 'event' THEN 3 ELSE 0 END DESC,
                     s.tiebreak DESC
            LIMIT {7}
            """;

        // V-32.29: category null ⇒ DBNull để `{1}::text IS NULL` bỏ qua filter.
        // Sự kiện đã kết thúc (ends_on < hôm nay giờ VN) không vào corpus. Câu không hỏi sự kiện thì bài event bị
        // giảm nửa điểm khi xếp — triển lãm "ở Văn Miếu" không chiếm chỗ bài lịch sử Văn Miếu.
        var rows = await _db.HanoiKnowledges
            .FromSqlRaw(sql, language, category ?? (object)DBNull.Value,
                terms.ToArray(), weights.ToArray(), MinScore, MinCorpusForThreshold,
                QueryIntent.IsStory(query), topK, // kể chuyện ⇒ ưu tiên history/culture hơn quán cùng tên phố
                VietnamToday(), QueryIntent.IsEvent(query))
            .AsNoTracking()
            .ToListAsync(ct);

        return MapRows(rows);
    }

    /// <summary>Tách token, bỏ dấu câu, stop-word và từ đệm theo ngôn ngữ.</summary>
    private static List<string> Tokenize(string query, string language)
    {
        var separators = new[] { ' ', '\t', '\n', '\r', ',', '.', '?', '!', ';', ':', '"', '\'', '(', ')', '—', '–', '-' };
        var isEn = language.Equals("en", StringComparison.OrdinalIgnoreCase);
        if (!isEn) query = ViStoryPhrases.Replace(query.Normalize(NormalizationForm.FormC), " ");
        return query.Split(separators, StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Any(char.IsLetterOrDigit))
            .Where(t => isEn ? !EnStopWords.Contains(t) : !ViStopWords.Contains(t) && !ViFillerWords.Contains(t))
            .ToList();
    }

    public async Task<IReadOnlyList<HanoiKnowledgeChunk>> GetEventsAsync(
        string language, DateOnly from, DateOnly to, int max, CancellationToken ct = default)
    {
        if (max <= 0) return Array.Empty<HanoiKnowledgeChunk>();
        var rows = await _db.HanoiKnowledges
            .Where(h => h.IsActive && h.Category == "event" && h.Language == language
                        && h.StartsOn != null && h.EndsOn != null && h.StartsOn <= to && h.EndsOn >= from)
            .AsNoTracking()
            .ToListAsync(ct);
        // Vài chục row ⇒ sắp trong bộ nhớ: sắp diễn ra / vừa bắt đầu trước, rồi sự kiện ngắn ngày (đặc biệt hơn
        // vở diễn chạy cả năm).
        return rows
            .OrderBy(r => r.StartsOn!.Value > from ? r.StartsOn.Value : from)
            .ThenBy(r => r.EndsOn!.Value.DayNumber - r.StartsOn!.Value.DayNumber)
            .ThenBy(r => r.Topic, StringComparer.Ordinal)
            .Take(max)
            .Select(ToChunk)
            .ToList();
    }

    internal static DateOnly VietnamToday() => DateOnly.FromDateTime(OpeningHours.VietnamNow());

    private static IReadOnlyList<HanoiKnowledgeChunk> MapRows(List<HanoiKnowledge> rows) =>
        rows.Select(ToChunk).ToList();

    private static HanoiKnowledgeChunk ToChunk(HanoiKnowledge r) =>
        new(r.Topic, r.Question, r.Answer, r.Source, r.Category, r.Aliases, r.Latitude, r.Longitude, r.OpeningHours, r.Dishes,
            r.StartsOn, r.EndsOn);
}
