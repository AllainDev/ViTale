using Application.DTOs.Admin;
using Application.Interfaces.Persistence;
using Application.Interfaces.Services;
using Domain.Constants;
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
[RequirePasswordChanged] // V3-02: như mọi controller nhân viên khác (StaffControllerBase)
public class QrController : ControllerBase
{
    private readonly IQrTokenAdminService _service;
    private readonly IQrExportService _export;
    private readonly IUnitOfWork _uow;
    private readonly IQrImportService _import;
    private readonly IStaffAudit _audit;

    public QrController(IQrTokenAdminService service, IQrExportService export, IUnitOfWork uow,
        IQrImportService import, IStaffAudit audit)
    {
        _service = service;
        _export = export;
        _uow = uow;
        _import = import;
        _audit = audit;
    }

    /// <summary>V3-01: xem trước file mã đã in (CSV) — không ghi mã, chỉ lưu bản xem trước 15 phút.</summary>
    [HttpPost("import/preview")]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> ImportPreview([FromForm] IFormFile? file, [FromForm] Guid productId, CancellationToken ct)
    {
        if (file == null || file.Length == 0 || file.Length > Application.Services.QrImportCsvParser.MaxBytes)
            throw new AppException("IMPORT_FILE_INVALID", 400, "File must be 1 byte to 2 MB.");
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        return Ok(await _import.PreviewAsync(ms.ToArray(), productId, GetCurrentStaffId(), ct));
    }

    /// <summary>V3-01: xác nhận bản xem trước ⇒ tạo lô + mã mới + gắn mã cũ vào lô (1 transaction).</summary>
    [HttpPost("import/commit")]
    [RequestSizeLimit(2 * 1024 * 1024)] // V3-22: danh sách token dài
    public async Task<IActionResult> ImportCommit([FromBody] QrImportCommitRequest body, CancellationToken ct)
    {
        var result = await _import.CommitAsync(body.PreviewId, body.BatchLabel, body.Note, GetCurrentStaffId(), ct);
        await _audit.LogAsync(StaffAuditActions.QrImported, "qr_batch", result.BatchId.ToString(),
            $"{result.Created} mới, {result.Attached} gắn, {result.Skipped} bỏ qua", ct: ct);
        return Ok(result);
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

    /// <summary>V27: xuất ZIP — body chỉ định tokenIds HOẶC batchId + includeRevoked.</summary>
    [HttpPost("export")]
    [RequestSizeLimit(2 * 1024 * 1024)] // V3-22: danh sách token dài
    public async Task<IActionResult> Export([FromBody] QrExportRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) throw new ValidationException("Invalid request body.");
        var staffId = GetCurrentStaffId();
        try
        {
            var (zip, fileName) = await _export.ExportAsync(request.TokenIds, request.BatchId, request.IncludeRevoked, staffId, ct);
            return File(zip, "application/zip", fileName);
        }
        catch (InvalidOperationException ex) when (ex.Message.StartsWith("EXPORT_TOO_LARGE"))
        {
            throw new AppException("EXPORT_TOO_LARGE", 400, "Tối đa 1000 mã mỗi lần tải.");
        }
    }

    [HttpGet("tokens/{tokenId:guid}")]
    public async Task<IActionResult> GetToken(Guid tokenId, CancellationToken ct)
    {
        var result = await _service.GetTokenAsync(tokenId, ct);
        return result is null ? NotFound() : Ok(result);
    }

    public record UpdateTokenBody(string? Note, DateTime? ExpiresAt);

    [HttpPatch("tokens/{tokenId:guid}")]
    public async Task<IActionResult> UpdateToken(Guid tokenId, [FromBody] UpdateTokenBody body, CancellationToken ct)
    {
        var staffId = GetCurrentStaffId();
        try { return Ok(await _service.UpdateTokenAsync(tokenId, body.Note, body.ExpiresAt, ct)); }
        catch (InvalidOperationException ex) when (ex.Message == "NOT_FOUND") { return NotFound(); }
    }

    public record RevokeBody(string Reason);

    [HttpPost("tokens/{tokenId:guid}/revoke")]
    public async Task<IActionResult> Revoke(Guid tokenId, [FromBody] RevokeBody body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body.Reason)) throw new ValidationException("Reason required.");
        var staffId = GetCurrentStaffId();
        try { return Ok(await _service.RevokeAsync(tokenId, body.Reason, staffId, ct)); }
        catch (InvalidOperationException ex) when (ex.Message == "NOT_FOUND") { return NotFound(); }
    }

    [HttpPost("tokens/{tokenId:guid}/restore")]
    public async Task<IActionResult> Restore(Guid tokenId, CancellationToken ct)
    {
        var staffId = GetCurrentStaffId();
        try { return Ok(await _service.RestoreAsync(tokenId, staffId, ct)); }
        catch (InvalidOperationException ex) when (ex.Message == "NOT_FOUND") { return NotFound(); }
        catch (InvalidOperationException ex) when (ex.Message == "TOKEN_NOT_RESTORABLE")
        {
            throw new AppException("TOKEN_NOT_RESTORABLE", 409, "Chỉ khôi phục được mã chưa từng có chủ.");
        }
    }

    [HttpDelete("tokens/{tokenId:guid}")]
    public async Task<IActionResult> Delete(Guid tokenId, CancellationToken ct)
    {
        var staffId = GetCurrentStaffId();
        try { await _service.DeleteAsync(tokenId, staffId, ct); return NoContent(); }
        catch (InvalidOperationException ex) when (ex.Message == "NOT_FOUND") { return NotFound(); }
        catch (InvalidOperationException ex) when (ex.Message == "TOKEN_NOT_DELETABLE")
        {
            throw new AppException("TOKEN_NOT_DELETABLE", 409, "Mã đã xuất/in hoặc đã có chủ — chỉ có thể thu hồi.");
        }
    }

    public record BulkRevokeBody(IReadOnlyList<Guid> TokenIds, string Reason);

    [HttpPost("tokens/bulk-revoke")]
    [RequestSizeLimit(2 * 1024 * 1024)] // V3-22: danh sách token dài
    public async Task<IActionResult> BulkRevoke([FromBody] BulkRevokeBody body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body.Reason)) throw new ValidationException("Reason required.");
        var staffId = GetCurrentStaffId();
        try { return Ok(await _service.BulkRevokeAsync(body.TokenIds, body.Reason, staffId, ct)); }
        catch (InvalidOperationException ex) when (ex.Message == "EXPORT_TOO_LARGE")
        {
            throw new AppException("EXPORT_TOO_LARGE", 400, "Tối đa 1000 mã mỗi lần.");
        }
    }

    public record BulkPrintBody(IReadOnlyList<Guid> TokenIds);

    [HttpPost("tokens/bulk-print")]
    [RequestSizeLimit(2 * 1024 * 1024)] // V3-22: danh sách token dài
    public async Task<IActionResult> BulkPrint([FromBody] BulkPrintBody body, CancellationToken ct)
    {
        var staffId = GetCurrentStaffId();
        try { return Ok(await _service.BulkMarkPrintedAsync(body.TokenIds, staffId, ct)); }
        catch (InvalidOperationException ex) when (ex.Message == "EXPORT_TOO_LARGE")
        {
            throw new AppException("EXPORT_TOO_LARGE", 400, "Tối đa 1000 mã mỗi lần.");
        }
    }

    public record TransferBody(string Email, string Reason);

    [HttpPost("tokens/{tokenId:guid}/transfer")]
    public async Task<IActionResult> Transfer(Guid tokenId, [FromBody] TransferBody body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body.Email)) throw new ValidationException("Email required.");
        if (string.IsNullOrWhiteSpace(body.Reason)) throw new ValidationException("Reason required.");
        var staffId = GetCurrentStaffId();
        try { return Ok(await _service.TransferAsync(tokenId, body.Email, body.Reason, staffId, ct)); }
        catch (InvalidOperationException ex) when (ex.Message == "NOT_FOUND") { return NotFound(); }
        catch (InvalidOperationException ex) when (ex.Message == "TRANSFER_TARGET_NOT_FOUND")
        {
            throw new AppException("TRANSFER_TARGET_NOT_FOUND", 404, "Không tìm thấy tài khoản với email này.");
        }
        catch (InvalidOperationException ex) when (ex.Message == "TOKEN_NOT_CLAIMED")
        {
            throw new AppException("TOKEN_NOT_CLAIMED", 409, "Mã chưa được nhận — không thể chuyển.");
        }
        catch (InvalidOperationException ex) when (ex.Message == "TOKEN_REVOKED")
        {
            throw new AppException("TOKEN_REVOKED", 409, "Mã đã thu hồi — không thể chuyển.");
        }
    }

    private Guid GetCurrentStaffId()
    {
        // V3-01: claim đúng là StaffClaims.StaffId ("tid" không bao giờ có ⇒ trước đây luôn Guid.Empty).
        var claim = User.FindFirst(StaffClaims.StaffId)?.Value;
        return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
    }
}