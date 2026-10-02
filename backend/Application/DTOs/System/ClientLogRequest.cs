using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.System;

public sealed class ClientLogRequest
{
    [Required, RegularExpression("^(error|warning)$")]
    public string Level { get; set; } = "error";

    [Required, MaxLength(2000)]
    public string Message { get; set; } = "";

    [MaxLength(8000)]
    public string? Stack { get; set; }

    [Required, MaxLength(512)]
    public string Url { get; set; } = "";

    [MaxLength(128)]
    public string? TraceId { get; set; }

    [MaxLength(64)]
    public string? ErrorCode { get; set; }
}