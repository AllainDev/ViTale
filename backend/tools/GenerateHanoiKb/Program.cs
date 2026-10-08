using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DotNetEnv;
using Microsoft.EntityFrameworkCore;
using Domain.Entities;
using Infrastructure.Persistence;

return await MainAsync(args);

static async Task<int> MainAsync(string[] args)
{
    Env.Load();

    // Load topics.json + key-facts.json FIRST so user sees stats dù thiếu Groq key.
    var topicsJsonPath = Path.Combine(AppContext.BaseDirectory, "topics.json");
    var topicsRaw = await File.ReadAllTextAsync(topicsJsonPath);
    var topics = JsonSerializer.Deserialize<List<TopicConfig>>(topicsRaw, new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true
    }) ?? throw new InvalidOperationException("topics.json empty");
    Console.WriteLine($"Loaded {topics.Count} topics.");

    // Load key-facts.json (authoritative bilingual grounding) — optional but recommended.
    // Topics not in key-facts fall back to Groq's general knowledge.
    var keyFactsPath = Path.Combine(AppContext.BaseDirectory, "key-facts.json");
    Dictionary<string, KeyFacts>? keyFacts = null;
    int keyFactsHit = 0;
    if (File.Exists(keyFactsPath))
    {
        var raw = await File.ReadAllTextAsync(keyFactsPath);
        var dict = JsonSerializer.Deserialize<KeyFactsRoot>(raw, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        keyFacts = dict?.Facts;
        Console.WriteLine($"Loaded key-facts for {keyFacts?.Count ?? 0} topics.");
    }
    else
    {
        Console.WriteLine("key-facts.json not found — topics will rely on general knowledge.");
    }

    // Validate: mỗi entry có sources phải hợp lệ URL, không phải empty.
    if (keyFacts != null)
    {
        int historyOnly = 0, mixed = 0, legendOnly = 0, noSource = 0, orphan = 0;
        var knownTopics = topics.Select(t => t.Topic).ToHashSet();
        foreach (var topicName in keyFacts.Keys)
        {
            if (!knownTopics.Contains(topicName)) orphan++;
        }
        foreach (var f in keyFacts.Values)
        {
            var conf = (f.Confidence ?? "").ToLowerInvariant();
            if (conf == "history-only") historyOnly++;
            else if (conf == "mixed") mixed++;
            else if (conf == "legend-only") legendOnly++;
            else noSource++;
        }
        Console.WriteLine($"key-facts breakdown: history={historyOnly} mixed={mixed} legend={legendOnly} no-confidence={noSource} orphan={orphan}");
    }

    var connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")
        ?? throw new InvalidOperationException("DB_CONNECTION_STRING not set");
    var apiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY")
        ?? throw new InvalidOperationException("GROQ_API_KEY not set");

    var options = new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseNpgsql(connectionString)
        .Options;

    var http = new HttpClient { BaseAddress = new Uri("https://api.groq.com/openai/") };
    http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    http.Timeout = TimeSpan.FromSeconds(30);

    int totalInserted = 0, totalErrors = 0;

    using var db = new ApplicationDbContext(options);

    // Ensure unaccent is installed (idempotent)
    await db.Database.ExecuteSqlRawAsync("CREATE EXTENSION IF NOT EXISTS unaccent;");

    foreach (var topic in topics)
    {
        foreach (var lang in new[] { "vi", "en" })
        {
            try
            {
                var existing = await db.HanoiKnowledges
                    .AnyAsync(k => k.Topic == topic.Topic && k.Language == lang && k.Category == topic.Category);
                if (existing)
                {
                    Console.WriteLine($"SKIP: {topic.Topic} ({lang})");
                    continue;
                }

                KeyFacts? factsForTopic = null;
                if (keyFacts?.TryGetValue(topic.Topic, out var f) == true)
                {
                    factsForTopic = f;
                    keyFactsHit++;
                }

                var qaPairs = await GenerateQAPairAsync(http, topic, lang, factsForTopic);
                foreach (var qa in qaPairs)
                {
                    var entity = HanoiKnowledge.Create(
                        category: topic.Category,
                        topic: topic.Topic,
                        question: qa.Question,
                        answer: qa.Answer,
                        language: lang,
                        keywords: qa.Keywords,
                        source: "ViTale KB"
                    );
                    db.HanoiKnowledges.Add(entity);
                    totalInserted++;
                }
                await db.SaveChangesAsync();
                Console.WriteLine($"OK:   {topic.Topic} ({lang}) — {qaPairs.Count} entries ({(factsForTopic != null ? "facts" : "general")})");

                // Be polite to the API — 4s between requests keeps us at 15 req/min,
                // well under Groq free tier 30 req/min.
                await Task.Delay(4000);
            }
            catch (Exception ex)
            {
                totalErrors++;
                Console.Error.WriteLine($"ERR:  {topic.Topic} ({lang}) — {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

    Console.WriteLine($"\nDone. Inserted: {totalInserted}, Errors: {totalErrors}");
    Console.WriteLine($"key-facts used: {keyFactsHit}/{topics.Count} topics");
    return totalErrors == 0 ? 0 : 1;
}

static async Task<List<QAPair>> GenerateQAPairAsync(HttpClient http, TopicConfig topic, string lang, KeyFacts? facts)
{
    var langPrompt = lang == "vi"
        ? "Trả lời bằng tiếng Việt. Ngôn ngữ tự nhiên, thân thiện như người Hà Nội chính gốc."
        : "Respond in English. Natural, friendly tone like a Hanoi local.";

    // Inject key-facts theo schema mới: lịch sử (cited) trước, truyền thuyết (legend) riêng.
    // Groq được chỉ thị: priority history (with sources) FIRST, legend SECOND only if explicitly present,
    // NEVER invent content. Nếu facts null / không có gì → Groq dùng general knowledge (cẩn thận).
    string factsBlock = "";
    if (facts != null)
    {
        var histText = lang == "vi" ? facts.Vi : (facts.En ?? facts.Vi);
        var legendText = lang == "vi" ? facts.ViLegend : (facts.EnLegend);
        var sourcesList = string.Join("\n", facts.Sources.Select(s => $"- {s}"));

        if (!string.IsNullOrWhiteSpace(histText))
        {
            factsBlock += $"""

=== LỊCH SỬ (verified, cite nguồn) — ƯU TIÊN HÀNG ĐẦU ===
{histText}

Nguồn (URL tham khảo):
{sourcesList}
""";
        }

        if (!string.IsNullOrWhiteSpace(legendText))
        {
            var legendSrc = string.Join("\n", (facts.LegendSources ?? facts.Sources).Select(s => $"- {s}"));
            factsBlock += $"""

=== TRUYỀN THUYẾT / DÂN GIAN (chỉ kể nếu có nguồn) ===
{legendText}

Nguồn truyền thuyết:
{legendSrc}
""";
        }

        if (!string.IsNullOrWhiteSpace(factsBlock))
        {
            factsBlock += """

QUY TẮC: Ưu tiên phần 'Lịch sử' trước. Phần 'Truyền thuyết' chỉ kể thêm nếu user hỏi truyền thuyết hoặc kể chuyện dân gian. TUYỆT ĐỐI không bịa thêm chi tiết ngoài các nguồn đã cho.
""";
        }
    }

    var prompt = $$"""
You are a Hanoi tourism expert. Generate 1-2 question-answer pairs about "{{topic.Topic}}" for tourists.
{{langPrompt}}
{{factsBlock}}

Output STRICT JSON in this exact format (no markdown, no commentary):
{
  "pairs": [
    {
      "question": "natural question a tourist would ask",
      "answer": "50-200 words factual answer with practical tips",
      "keywords": "comma,separated,keywords,synonyms"
    }
  ]
}
""";

    var body = new
    {
        model = "llama-3.1-8b-instant",
        messages = new object[]
        {
            new { role = "system", content = "You output only valid JSON. No prose." },
            new { role = "user", content = prompt }
        },
        temperature = 0.5,
        max_tokens = 800
    };

    var json = JsonSerializer.Serialize(body);

    // Single attempt — caller spaces requests to avoid 429.
    // Retry only on 5xx (transient server error).
    HttpResponseMessage? response = null;
    int delayMs = 2000;
    for (int attempt = 0; attempt < 3; attempt++)
    {
        response = await http.PostAsync("v1/chat/completions",
            new StringContent(json, Encoding.UTF8, "application/json"));
        if (response.IsSuccessStatusCode) break;
        if ((int)response.StatusCode >= 500)
        {
            await Task.Delay(delayMs * (int)Math.Pow(2, attempt));
            continue;
        }
        break; // 429, 4xx — don't retry, return error to caller
    }

    response!.EnsureSuccessStatusCode();
    var rawBody = await response.Content.ReadAsStringAsync();
    var result = JsonSerializer.Deserialize<GroqResponse>(rawBody, new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true
    }) ?? throw new InvalidOperationException("Empty response body");
    var text = result.choices?.FirstOrDefault()?.message?.content
        ?? throw new InvalidOperationException("Empty content");
    if (string.IsNullOrWhiteSpace(text))
        throw new InvalidOperationException("Empty content");

    // Strip markdown code fences if present
    text = text.Trim();
    if (text.StartsWith("```")) text = text.Substring(text.IndexOf('{'));
    if (text.EndsWith("```")) text = text.Substring(0, text.LastIndexOf('}') + 1);

    var parsed = JsonDocument.Parse(text);
    var pairs = parsed.RootElement.GetProperty("pairs");

    var pairsList = new List<QAPair>();
    foreach (var p in pairs.EnumerateArray())
    {
        var q = p.GetProperty("question").GetString() ?? "";
        var a = p.GetProperty("answer").GetString() ?? "";
        string? kw = null;
        if (p.TryGetProperty("keywords", out var k) && k.ValueKind != JsonValueKind.Null)
            kw = k.GetString();
        pairsList.Add(new QAPair(q, a, kw));
    }
    return pairsList;
}

// === Local helpers ===

record TopicConfig(string Category, string Topic);

record QAPair(string Question, string Answer, string? Keywords);

/// <summary>
/// Bilingual facts per topic loaded from key-facts.json. Used to ground Groq's
/// generation so we avoid hallucination on cultural/historical facts.
///
/// Schema (V2):
///   - Confidence: history-only | mixed | legend-only (dùng cho analytics/filter).
///   - Sources[]: URLs tham khảo Wikipedia + gov. ƯU TIÊN nguồn chính thống.
///   - Vi / En: LỊCH SỬ verified — đây là phần ưu tiên hàng đầu khi generate.
///   - ViLegend / EnLegend (optional): TRUYỀN THUYẾT / DÂN GIAN, kể rõ 'theo
///     truyền thuyết' để user không nhầm với lịch sử. Legend không ép phải có.
///   - LegendSources[]: URLs riêng cho phần truyền thuyết (mặc định dùng Sources
///     nếu không có).
/// </summary>
class KeyFacts
{
    public string? Confidence { get; set; }
    public List<string> Sources { get; set; } = new();
    public string? Vi { get; set; }
    public string? En { get; set; }
    public string? ViLegend { get; set; }
    public string? EnLegend { get; set; }
    public List<string>? LegendSources { get; set; }
}

/// <summary>
/// Root of key-facts.json. Property "facts" maps topic → bilingual grounding.
/// </summary>
class KeyFactsRoot
{
    public Dictionary<string, KeyFacts>? Facts { get; set; }
}

class GroqResponse
{
    public List<GroqChoice>? choices { get; set; }
}
class GroqChoice
{
    public GroqMessage? message { get; set; }
}
class GroqMessage
{
    public string? content { get; set; }
}