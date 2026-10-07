using Application.DTOs.Quota;
using Application.Interfaces.Services;
using Application.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace WebApi.Controllers;

[ApiController]
[Route("api/v1/quota")]
public class QuotaController : BaseController
{
    private readonly IQuotaService _quota;
    private readonly IMemoryCache _cache;

    public QuotaController(IQuotaService quota, IMemoryCache cache)
    {
        _quota = quota;
        _cache = cache;
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetStatus(CancellationToken ct) =>
        Ok(await _quota.GetStatusAsync(CurrentTraveler.Id, ct));

    /// <summary>
    /// Lời chào upsell khi hết lượt — không tốn lượt, không lưu lịch sử. Chỉ tiếng Việt (Phase 1).
    /// Chống đốt token: mỗi tài khoản gọi LLM tối đa 1 lần / 10 phút, các lần bấm khác nhận câu cố định.
    /// </summary>
    [HttpPost("greeting")]
    public async Task<IActionResult> Greeting([FromBody] GreetingRequest? body, CancellationToken ct)
    {
        var key = $"quota-greeting:{CurrentTraveler.Id}";
        if (_cache.TryGetValue(key, out _))
            return Ok(new GreetingResponse(QuotaService.GreetingFallbackVi, null));
        _cache.Set(key, true, TimeSpan.FromMinutes(10));
        return Ok(await _quota.GenerateGreetingAsync(CurrentTraveler.Id, "vi", ct));
    }
}
