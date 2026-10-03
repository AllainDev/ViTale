using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Admin;

public record CreateQrBatchRequest(
    [property: Required] Guid ProductId,
    [property: Range(1, 1000)] int Count,
    string? Label,
    string? Note);