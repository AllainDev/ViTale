namespace Application.DTOs;

/// <summary>Body cho POST /api/v1/admin/products/{id}/images.</summary>
public record AddProductImageRequest(
    string Url,
    string AltEn,
    string AltVi,
    string? CaptionEn,
    string? CaptionVi);