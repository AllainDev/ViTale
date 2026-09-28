namespace Application.DTOs;

/// <summary>Một dòng trang phục nhập từ admin form (tên tiếng Việt + ghi chú tuỳ chọn).</summary>
public record OutfitItemInput(string Name, string? Note);