using System.Runtime.CompilerServices;
using Application.Interfaces.Services;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// Composes multiple IChatProvider instances into a failover chain.
/// Tries providers in priority order (0 = primary). On retryable errors
/// (network timeout), falls back to the next provider. Wraps all failures
/// into AiServiceException so ExceptionHandlingMiddleware returns 503.
/// </summary>
public class ChatProviderChain : IChatProvider
{
    private readonly IReadOnlyList<IChatProvider> _providers;
    private readonly ILogger<ChatProviderChain> _logger;

    public string Name => _providers.FirstOrDefault()?.Name ?? "empty-chain";
    public int Priority => _providers.FirstOrDefault()?.Priority ?? 0;
    public bool SupportsToolCalling => _providers.Any(p => p.SupportsToolCalling);

    public ChatProviderChain(IReadOnlyList<IChatProvider> providers, ILogger<ChatProviderChain> logger)
    {
        _providers = providers.OrderBy(p => p.Priority).ToList();
        _logger = logger;
    }

    public async Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest request, CancellationToken ct = default)
    {
        var errors = new List<Exception>();
        foreach (var provider in _providers)
        {
            try
            {
                var result = await provider.CompleteAsync(request, ct);
                if (errors.Count > 0)
                    _logger.LogInformation("Provider {Name} succeeded after {N} fallbacks", provider.Name, errors.Count);
                return result;
            }
            catch (Exception ex) when (IsRetryable(ex))
            {
                _logger.LogWarning(ex, "Provider {Name} failed (retryable), trying next provider.", provider.Name);
                errors.Add(ex);
            }
            catch (Exception ex)
            {
                // Non-retryable (e.g. bad request, auth error) — log and stop immediately
                _logger.LogError(ex, "Provider {Name} failed with non-retryable error.", provider.Name);
                throw new AiServiceException($"AI provider '{provider.Name}' error: {ex.Message}");
            }
        }

        // All providers exhausted
        var innerMessages = string.Join("; ", errors.Select(e => e.Message));
        _logger.LogError("All {Count} chat providers failed. Errors: {Errors}", _providers.Count, innerMessages);
        throw new AiServiceException($"All AI providers are currently unavailable. ({innerMessages})");
    }

    /// <summary>
    /// Streaming delegation: thử từng provider; provider nào fail với lỗi retryable
    /// (network/timeout) thì thử provider tiếp theo. Khi một provider đã bắt đầu
    /// stream chunk, KHÔNG fallback nữa (đã gửi bytes rồi) — caller nhận chunks cho
    /// đến khi provider hiện tại kết thúc hoặc lỗi non-retryable.
    ///
    /// Để hỗ trợ failover linh hoạt hơn, controller nên gọi trực tiếp
    /// <see cref="IChatProvider.CompleteStreamAsync"/> trên provider chain được build
    /// sẵn; implementation này fail-fast đơn giản cho failover cùng request.
    /// </summary>
    public async IAsyncEnumerable<ChatStreamChunk> CompleteStreamAsync(
        ChatCompletionRequest request,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var errors = new List<Exception>();
        foreach (var provider in _providers)
        {
            IAsyncEnumerator<ChatStreamChunk>? enumerator = null;
            try
            {
                enumerator = provider.CompleteStreamAsync(request, ct).GetAsyncEnumerator(ct);
                bool first = true;
                while (true)
                {
                    bool hasMore;
                    try
                    {
                        hasMore = await enumerator.MoveNextAsync();
                    }
                    catch (Exception ex) when (IsRetryable(ex) && first)
                    {
                        // Provider chưa gửi chunk nào + lỗi retryable → thử provider tiếp
                        _logger.LogWarning(ex,
                            "Provider {Name} failed before streaming any chunk (retryable), trying next.",
                            provider.Name);
                        errors.Add(ex);
                        break;
                    }

                    if (!hasMore) yield break;
                    // Chunk đầu đã là lỗi (vd MiniMax "HTTP 429: Token Plan usage limit reached") ⇒ chưa gửi gì cho khách,
                    // còn provider sau thì thử tiếp; provider cuối thì để vòng ngoài báo "All providers failed".
                    if (first && enumerator.Current.Kind == ChatStreamKind.Error && provider != _providers[^1])
                    {
                        _logger.LogWarning("Provider {Name} stream error before any content: {Err}. Trying next.",
                            provider.Name, enumerator.Current.Delta);
                        errors.Add(new InvalidOperationException(enumerator.Current.Delta ?? "stream error"));
                        break;
                    }
                    first = false;
                    yield return enumerator.Current;
                }

                if (first)
                {
                    // Provider chạy hết mà không gửi chunk nào (unusual) → thử tiếp
                    _logger.LogWarning("Provider {Name} returned no chunks, trying next.", provider.Name);
                    errors.Add(new InvalidOperationException("Empty stream"));
                    continue;
                }
                yield break;
            }
            finally
            {
                if (enumerator != null) await enumerator.DisposeAsync();
            }
        }

        var innerMessages = string.Join("; ", errors.Select(e => e.Message));
        _logger.LogError("All {Count} chat providers failed to stream. Errors: {Errors}",
            _providers.Count, innerMessages);
        yield return new ChatStreamChunk(
            ChatStreamKind.Error,
            Delta: $"All providers failed: {innerMessages}");
    }

    /// <summary>
    /// Lỗi mạng / timeout, HTTP 429 (rate limit, hết Token Plan MiniMax — code 2056) và 5xx ⇒ thử provider sau.
    /// 4xx còn lại (auth, bad request) KHÔNG retry.
    /// </summary>
    internal static bool IsRetryable(Exception ex)
        => ex is TaskCanceledException
        || (ex is HttpRequestException hre && (hre.StatusCode is null // null = network-level, not HTTP error
            || (int)hre.StatusCode == 429 || (int)hre.StatusCode >= 500));
}