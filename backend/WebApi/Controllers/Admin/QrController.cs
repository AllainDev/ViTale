using Application.DTOs.Admin;
using Application.Interfaces.Persistence;
using Application.Interfaces.Services;
using Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApi.Controllers.Admin;
using WebApi.Security;

namespace WebApi.Controllers.Admin;

/// <summary>V27: API quản lý mã QR (Manager) — lô, mã, thao tác hàng loạt.</summary>
[ApiController]
[Route("api/v1/admin/qr")]
[Authorize(Policy = StaffPolicies.Manager)]
public class QrController : ControllerBase
{
    private readonly IQrTokenAdminService _service;
    private readonly IUnitOfWork _uow;

    public QrController(IQrTokenAdminService service, IUnitOfWork uow)
    {
        _service = service;
        _uow = uow;
    }

    [HttpGet("batches")]
    public async Task<IActionResult> ListBatches(
        [FromQuery] Guid? productId,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken ct)
    {
        var p = PageRequest.From(page, pageSize);
        var result = await _service.ListBatchesAsync(productId, p.Page, p.PageSize, ct);
        return Ok(result);
    }

    [HttpGet("tokens")]
    public async Task<IActionResult> ListTokens(
        [FromQuery] Guid? productId,
        [FromQuery] Guid? batchId,
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] string? ownerEmail,
        [FromQuery] bool? printed,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken ct)
    {
        var p = PageRequest.From(page, pageSize);
        var filter = new QrTokenFilter(productId, batchId, status, search, ownerEmail, printed);
        var result = await _service.ListTokensAsync(filter, p.Page, p.PageSize, ct);
        return Ok(result);
    }

    [HttpPost("batches")]
    public async Task<IActionResult> CreateBatch([FromBody] CreateQrBatchRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) throw new ValidationException("Invalid request body.");
        var staffId = GetCurrentStaffId();
        var result = await _service.CreateBatchAsync(request.ProductId, request.Count, request.Label, request.Note, staffId, ct);
        return Ok(result);
    }

    private Guid GetCurrentStaffId()
    {
        var claim = User.FindFirst("tid")?.Value ?? User.FindFirst("tenantid")?.Value;
        return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
    }
}