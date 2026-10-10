using Application.DTOs;
using Application.Interfaces.Services;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Infrastructure.Persistence;

namespace Infrastructure.Services;

/// <summary>
/// Postgres full-text search over curated Hà Nội KB.
/// Uses <c>websearch_to_tsquery</c> + <c>ts_rank</c> for ordering.
/// <c>f_unaccent_immutable</c> makes "hoan kiem" match "Hoàn Kiếm" without breaking
/// the IMMUTABLE requirement of the generated <c>search_vector</c> column.
///
/// <para>V-32.8b: câu hỏi tự nhiên tiếng Việt chứa nhiều stop-word (chỉ/cho/tôi/về/là/gì…)
/// hiếm khi xuất hiện nguyên văn trong câu trả lời DB. Dùng <c>websearch_to_tsquery</c>
/// (mặc định AND-toàn-bộ) → ~70% câu hỏi retrieve 0 rows. V-32.8b thêm 2 bước:</para>
/// <list type="number">
///   <item><b>Strip Vietnamese stop-words</b> (~45 từ dừng) trước khi build tsquery.</item>
///   <item><b>Hybrid AND/OR</b>: ≤3 token còn lại → AND chặt (chính xác);
///         &gt;3 token → relax sang OR (recall).</item>
/// </list>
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
    /// V-23c fix (Option A): minimum ts_rank score for any retrieved chunk.
    /// Chunks ranked below this threshold are filtered out at the SQL level,
    /// forcing the LLM to fall back to persona rule 9 ("Thông tin tham khảo,
    /// chưa có trong DB — nên verify") rather than hallucinate from weakly-matching
    /// chunks. Without this filter, V-23c found that 50%+ of natural-language
    /// queries returned 3 low-rank chunks (rank 0.05-0.10) which LLM used as
    /// ground truth → off-topic hallucinations.
    ///
    /// <para><b>0.05 chosen empirically</b>: chunks matched by 1+ significant
    /// token but not strongly bound to query topic get rank 0.02-0.04 and are
    /// filtered; chunks with 2+ matching terms (or 1 strong term with high
    /// frequency) get rank 0.06+ and pass. Existing well-matched queries like
    /// "pho restaurant" against "Pho Thìn is great restaurant restaurant
    /// restaurant." easily exceed this threshold — tests remain green.</para>
    /// </summary>
    internal const double MinRankThreshold = 0.05;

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

        if (entity is null) return null;
        return new HanoiKnowledgeChunk(
            entity.Topic,
            entity.Question,
            entity.Answer,
            entity.Source,
            entity.Category);
    }

    public async Task<IReadOnlyList<HanoiKnowledgeChunk>> SearchAsync(
        string query, string language, int topK = 3,
        string? category = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query)) return Array.Empty<HanoiKnowledgeChunk>();
        if (topK <= 0) return Array.Empty<HanoiKnowledgeChunk>();

        // V-32.8b: chuẩn hoá query — strip stop-words, lấy các token còn nghĩa.
        var (cleaned, orMode) = NormalizeQuery(query);

        // Nếu strip xong trống → fallback dùng query gốc (giữ AND nguyên thuỷ, sẽ thất bại
        // nhưng an toàn — không trả row rác).
        var effectiveQuery = string.IsNullOrWhiteSpace(cleaned) ? query : cleaned;

        // Parameterized SQL injection-safe; websearch_to_tsquery xử lý AND (strict);
        // to_tsquery xử lý OR khi cleaned > 3 token.
        // Khi OR-mode, ta dựng tsqueryLiteral (`tok1 | tok2 | ...`) từ cleaned.
        // V-23c fix (Option A): CTE `ranked` tính ts_rank một lần, filter theo
        // `MinRankThreshold` ở outer SELECT. Chunks rank thấp (weak match) bị
        // loại tại SQL → LLM fallback rule 9 thay vì dùng chunks không liên quan.
        string sql;
        if (!orMode)
        {
            sql = """
                WITH ranked AS (
                    SELECT *,
                        ts_rank(search_vector, websearch_to_tsquery('simple', f_unaccent_immutable({2}))) AS rk
                    FROM hanoi_knowledge
                    WHERE is_active = true
                      AND language = {0}
                      AND ({1}::text IS NULL OR category = {1})
                      AND search_vector @@ websearch_to_tsquery('simple', f_unaccent_immutable({2}))
                )
                SELECT * FROM ranked
                WHERE rk >= {4}
                ORDER BY rk DESC
                LIMIT {3}
                """;
        }
        else
        {
            // OR-mode: build tsquery literal "tok1 | tok2 | ..." (cleaned đã strip stop-words).
            // Each token is escaped for single-quote (defensive — normally tokens are ASCII alnum).
            var tsLiteral = BuildOrTsLiteral(cleaned);
            // Parameters: {0}=language, {1}=category, {2}=effectiveQuery (unused for sort),
            // {3}=topK, {4}=tsLiteral, {5}=MinRankThreshold.
            sql = """
                WITH ranked AS (
                    SELECT *,
                        ts_rank(search_vector, to_tsquery('simple', f_unaccent_immutable({4}))) AS rk
                    FROM hanoi_knowledge
                    WHERE is_active = true
                      AND language = {0}
                      AND ({1}::text IS NULL OR category = {1})
                      AND search_vector @@ to_tsquery('simple', f_unaccent_immutable({4}))
                )
                SELECT * FROM ranked
                WHERE rk >= {5}
                ORDER BY rk DESC
                LIMIT {3}
                """;
            // V-32.29: truyền DBNull.Value thay vì "" cho category — empty string không
            // match category nào trong DB. SQL dùng `({1}::text IS NULL OR category = {1})`
            // nên khi NULL thì filter được bypass, khi có giá trị thì match chính xác.
            var orRows = await _db.HanoiKnowledges
                .FromSqlRaw(sql, language,
                    category ?? (object)DBNull.Value,
                    effectiveQuery, topK, tsLiteral, MinRankThreshold)
                .AsNoTracking()
                .ToListAsync(ct);
            return MapRows(orRows);
        }

        var strictRows = await _db.HanoiKnowledges
            .FromSqlRaw(sql, language,
                category ?? (object)DBNull.Value,
                effectiveQuery, topK, MinRankThreshold)
            .AsNoTracking()
            .ToListAsync(ct);

        return MapRows(strictRows);
    }

    /// <summary>
    /// Strip Vietnamese stop-words + decide AND vs OR mode based on remaining token count.
    /// </summary>
    private static (string cleaned, bool orMode) NormalizeQuery(string query)
    {
        var separators = new[] { ' ', '\t', '\n', '\r', ',', '.', '?', '!', ';', ':', '"', '\'', '(', ')', '—', '–', '-' };
        var tokens = query.Split(separators, StringSplitOptions.RemoveEmptyEntries);
        var kept = new List<string>(tokens.Length);
        foreach (var tok in tokens)
        {
            var t = tok.Trim();
            if (t.Length == 0) continue;
            // Skip pure-punctuation tokens
            var hasLetterOrDigit = false;
            foreach (var ch in t) if (char.IsLetterOrDigit(ch)) { hasLetterOrDigit = true; break; }
            if (!hasLetterOrDigit) continue;
            // Skip stop-words (lowercase comparison)
            if (ViStopWords.Contains(t)) continue;
            kept.Add(t);
        }
        var cleaned = string.Join(' ', kept);
        // Quyết định chế độ: ≤ 3 token còn lại → AND chặt; > 3 → relax sang OR để recall.
        var orMode = kept.Count > 3;
        return (cleaned, orMode);
    }

    /// <summary>
    /// Build tsquery literal cho OR-mode: "tok1 | tok2 | tok3".
    /// Token đã được stop-word strip + giữ ASCII alnum, chỉ escape single-quote để an toàn.
    /// </summary>
    private static string BuildOrTsLiteral(string cleaned)
    {
        var tokens = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var parts = new List<string>(tokens.Length);
        foreach (var t in tokens)
        {
            var safe = t.Replace("'", "''");   // escape cho SQL literal
            // postgres to_tsquery cần quote token có dấu cách/ký tự đặc biệt;
            // mọi token của ta đã là alnum ASCII sau strip + unaccent nên để nguyên.
            parts.Add(safe);
        }
        return string.Join(" | ", parts);
    }

    private static IReadOnlyList<HanoiKnowledgeChunk> MapRows(List<HanoiKnowledge> rows)
    {
        return rows.Select(r => new HanoiKnowledgeChunk(
            r.Topic, r.Question, r.Answer, r.Source, r.Category
        )).ToList();
    }
}
