namespace Domain.ValueObjects;

/// <summary>
/// Một món trong trang phục của búp bê (vd "Nón quai thao").
/// <see cref="Name"/> giữ nguyên tiếng Việt có dấu; <see cref="Note"/> là câu giải thích theo ngôn ngữ của danh sách chứa nó.
/// </summary>
public sealed record OutfitItem(string Name, string? Note);
