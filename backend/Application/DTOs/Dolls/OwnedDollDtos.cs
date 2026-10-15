namespace Application.DTOs.Dolls;

/// <summary>V10: búp bê khách sở hữu (01-CONTRACTS mục D — <c>OwnedDoll</c>).</summary>
public sealed record OwnedDollModelDto(string Url, double Scale, double PositionY);

/// <summary><c>Model</c> null khi model của búp bê đã sở hữu bị gỡ — frontend dùng model mặc định.</summary>
public sealed record OwnedDollDto(Guid ProductId, string? Slug, string NameEn, string? NameVi, string? CoverImageUrl, DateTime ClaimedAt, OwnedDollModelDto? Model);

public sealed record ClaimDollRequest(string Token);

public sealed record ClaimDollResponse(bool AlreadyOwned, OwnedDollDto Doll, int RetroactiveBonusXp);

/// <summary>V4-17: Premium mua online (D5/D6) — hiện như "bản online" của Nàng Tấm khi khách chưa có búp bê QR.</summary>
public sealed record OnlinePassDto(Guid? ProductId, string Status, DateTime ExpiresAt);

public sealed record MyDollsResponse(Guid? ActiveDollId, IReadOnlyList<OwnedDollDto> Dolls, OnlinePassDto? OnlinePass = null);

public sealed record SetActiveDollRequest(Guid ProductId);
