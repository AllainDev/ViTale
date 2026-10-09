using Application.Interfaces.Services;
using Infrastructure.Services.Providers;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// Reads .env configuration and builds a ChatProviderChain with:
///   - 1+ GroqChatProvider (from comma-separated GROQ_API_KEYS)
///   - 1 MiniMaxChatProvider (if MINIMAX_API_KEY is set)
///
/// Convention: among enabled providers, the FIRST one added gets lowest
/// priority number (= highest priority = primary); later ones become fallback.
///
/// MiniMax is the primary model (owner decision 2026-10-07); Groq is an optional fallback.
/// Vietnamese word-merge issues of MiniMax (F-046) are handled by the optional segmenter (SEGMENTER_URL).
/// </summary>
public class ChatProviderChainBuilder
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly ILoggerFactory _loggerFactory;

    public ChatProviderChainBuilder(IHttpClientFactory httpFactory, ILoggerFactory loggerFactory)
    {
        _httpFactory = httpFactory;
        _loggerFactory = loggerFactory;
    }

    public ChatProviderChain Build()
    {
        var providers = new List<IChatProvider>();
        int priority = 0;

        // V3-22: provider giả cho kiểm thử tải — chỉ ở môi trường Development hoặc LoadTest (container đo tải local,
        // hành vi như production nhưng không log SQL), không bao giờ ở Production.
        if (string.Equals(Environment.GetEnvironmentVariable("AI_PROVIDER"), "mock", StringComparison.OrdinalIgnoreCase)
            && Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") is "Development" or "LoadTest")
            return new ChatProviderChain([new MockChatProvider()], _loggerFactory.CreateLogger<ChatProviderChain>());

        // ── MiniMax (if enabled) — added FIRST so it is the primary (chủ dự án 2026-10-07) ──
        // F-046: MiniMax M-series has BPE issues with Vietnamese conversational
        // data (model layer bug — "Sparse Token Forgetting"). Lỗi dính chữ được sửa bởi segmenter tuỳ chọn
        // (SEGMENTER_URL) trong ChatController.
        var minimaxKey = Environment.GetEnvironmentVariable("MINIMAX_API_KEY");
        if (!string.IsNullOrWhiteSpace(minimaxKey))
        {
            // Base URL OpenAI-compatible hiện hành của MiniMax.
            // Tài khoản khu vực khác có thể dùng host khác — override bằng MINIMAX_BASE_URL.
            var minimaxBaseUrl = Environment.GetEnvironmentVariable("MINIMAX_BASE_URL")
                                 ?? "https://api.minimax.io/v1";
            var minimaxModel = Environment.GetEnvironmentVariable("MINIMAX_MODEL")
                               ?? "MiniMax-M2.5";

            // Model dòng M2 trở lên CÓ hỗ trợ tool calling. Mặc định vẫn tắt cho an toàn;
            // đặt MINIMAX_SUPPORTS_TOOLS=true để bật luồng tool trong ChatController.
            var minimaxTools = string.Equals(
                Environment.GetEnvironmentVariable("MINIMAX_SUPPORTS_TOOLS"),
                "true", StringComparison.OrdinalIgnoreCase);

            providers.Add(new MiniMaxChatProvider(
                _httpFactory,
                _loggerFactory.CreateLogger<MiniMaxChatProvider>(),
                name: "minimax",
                apiKey: minimaxKey,
                baseUrl: minimaxBaseUrl,
                model: minimaxModel,
                priority: priority++,  // primary
                supportsToolCalling: minimaxTools
            ));
        }

        // ── Groq providers (from comma-separated keys) — fallback only, used when GROQ_API_KEYS is set ──
        // F-046 fix: Groq `openai/gpt-oss-20b` (default) hoặc `openai/gpt-oss-120b` (nếu
        // GROQ_MODEL override) — model OpenAI OSS, multilingual, output tiếng Việt sạch,
        // không bị BPE-merged tokens như MiniMax M-series. Latency ~0.2-0.5s cho ~250 tokens.
        var groqKeys = Environment.GetEnvironmentVariable("GROQ_API_KEYS");
        if (!string.IsNullOrWhiteSpace(groqKeys))
        {
            var groqBaseUrl = Environment.GetEnvironmentVariable("GROQ_BASE_URL")
                              ?? "https://api.groq.com/openai/v1";
            // Default model đã đổi từ llama-3.1-8b-instant (Groq free tier không còn)
            // sang openai/gpt-oss-20b (nhanh, đủ tốt cho tiếng Việt, ít token hơn 120B).
            var groqModel = Environment.GetEnvironmentVariable("GROQ_MODEL")
                            ?? "openai/gpt-oss-20b";

            var keys = groqKeys.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            // Earlier keys = higher priority (fallback); last key = lowest priority number = primary
            for (int i = 0; i < keys.Length; i++)
            {
                providers.Add(new GroqChatProvider(
                    _httpFactory,
                    _loggerFactory.CreateLogger<GroqChatProvider>(),
                    name: $"groq-{i + 1}",
                    apiKey: keys[i],
                    baseUrl: groqBaseUrl,
                    model: groqModel,
                    priority: priority++
                ));
            }
        }

        if (providers.Count == 0)
            throw new InvalidOperationException(
                "No chat providers configured. Set GROQ_API_KEYS or MINIMAX_API_KEY in .env.");

        var chain = new ChatProviderChain(providers, _loggerFactory.CreateLogger<ChatProviderChain>());
        return chain;
    }
}
