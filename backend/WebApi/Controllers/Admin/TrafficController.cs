using Application.DTOs.Admin;
using Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApi.Security;

namespace WebApi.Controllers.Admin;

/// <summary>Traffic dashboard (Admin + Manager): lưu lượng, thiết bị, quốc gia, chat theo giờ/ngày VN.</summary>
[Route("api/v1/admin/traffic")]
[Authorize(Policy = StaffPolicies.AnyStaff)]
public class TrafficController(TrafficReportService traffic) : StaffControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? range, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] string? device, [FromQuery] string? country, [FromQuery] string? path, CancellationToken ct)
        => Ok(await traffic.GetAsync(new TrafficQuery(range, from, to, device, country, path), ct));
}
