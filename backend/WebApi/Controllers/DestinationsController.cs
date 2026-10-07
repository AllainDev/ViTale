using Application.Interfaces.Services;
using Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

/// <summary>V3-10: điểm đến công khai theo tỉnh (chỉ điểm is_published).</summary>
[ApiController]
[Route("api/v1/destinations")]
public class DestinationsController : ControllerBase
{
    private readonly IDestinationService _service;
    public DestinationsController(IDestinationService service) { _service = service; }

    private static string Lang(string? lang) => lang == "vi" ? "vi" : "en";

    [HttpGet("provinces")]
    public async Task<IActionResult> Provinces([FromQuery] string? lang, CancellationToken ct)
    {
        Response.Headers.CacheControl = "public, max-age=300";
        return Ok(await _service.GetProvincesAsync(Lang(lang), ct));
    }

    [HttpGet("provinces/{provinceCode}")]
    public async Task<IActionResult> Province(string provinceCode, [FromQuery] string? lang, CancellationToken ct)
    {
        var data = await _service.GetProvinceAsync(provinceCode, Lang(lang), ct)
            ?? throw new AppException("NOT_FOUND", 404, "Province has no published destinations.");
        Response.Headers.CacheControl = "public, max-age=300";
        return Ok(data);
    }
}
