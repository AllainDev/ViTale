using Application.DTOs;
using Application.Interfaces.Services;
using Application.Interfaces.Persistence;
using Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace WebApi.Controllers;

/// <summary>
/// Exposes gamification endpoints: GPS check-in and user status.
/// GET  /api/v1/gamification/status
/// POST /api/v1/gamification/checkin
/// GET  /api/v1/gamification/checkpoints/nearby
/// </summary>
public class GamificationController : BaseController
{
    private readonly ICheckinService _checkinService;
    private readonly IGamificationService _gamificationService;
    private readonly Application.Interfaces.Services.IGeolocationService _geo;
    private readonly IUnitOfWork _uow;
    private readonly Infrastructure.Persistence.ApplicationDbContext _db;

    public GamificationController(
        ICheckinService checkinService,
        IGamificationService gamificationService,
        Application.Interfaces.Services.IGeolocationService geo,
        IUnitOfWork uow,
        Infrastructure.Persistence.ApplicationDbContext db)
    {
        _db = db;
        _checkinService = checkinService;
        _gamificationService = gamificationService;
        _geo = geo;
        _uow = uow;
    }

    // ── POST /api/v1/gamification/checkin ─────────────────────────────────────

    /// <summary>
    /// Processes a GPS-based gamification check-in.
    /// Accepts optional doll token (from QR scan) for bonus XP.
    /// </summary>
    [HttpPost("gamification/checkin")]
    public async Task<IActionResult> Checkin(
        [FromBody] GamificationCheckinRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            throw new ValidationException("Invalid request body.");

        // OWASP A09: do NOT log GPS coordinates to console — privacy violation.
        // (Request-level structured logging is done by Serilog request middleware.)

        var travelerId = (await GetCurrentTravelerAsync()).Id;

        // OWASP A09: ExceptionHandlingMiddleware handles all unhandled exceptions.
        // Domain exceptions (ValidationException, etc.) flow through it and never
        // expose internal details. Do NOT catch Exception here to leak ex.Message.
        var result = await _checkinService.ProcessGamificationCheckinAsync(
            travelerId,
            request.Latitude,
            request.Longitude,
            request.AccuracyMeters,
            request.CheckpointId,
            ct);

        if (!result.Success)
        {
            var statusCode = result.ErrorCode switch
            {
                "INVALID_COORDS" => 400,
                "GPS_INACCURATE" => 422,
                "OUT_OF_RANGE"   => 404,
                "MOVING_TOO_FAST" => 422,
                "INVALID_TOKEN"  => 400,
                "ALREADY_COMPLETED"    => 409,
                "BONUS_ALREADY_AWARDED" => 409,
                "NO_XP_AVAILABLE"      => 409,
                _ => 500
            };

            throw new AppException(result.ErrorCode ?? "CHECKIN_FAILED", statusCode, result.ErrorMessage, result.ErrorDetails);
        }

        return Ok(new CheckinResponse
        {
            Success = true,
            CheckpointId = result.CheckpointId,
            CheckpointName = result.CheckpointName,
            CheckpointRegion = result.CheckpointRegion,
            StoryAssetUrl = result.StoryAssetUrl,
            XpAwarded = result.XpAwarded,
            TotalXp = result.TotalXp,
            CurrentLevel = result.CurrentLevel,
            NextLevelXp = result.NextLevelXp,
            LeveledUp = result.LeveledUp,
            IsNewStamp = result.IsNewStamp,
            HasDollBonus = result.HasDollBonus,
            DollName = result.DollName,
            DollRegion = result.DollRegion
        });
    }

    // ── POST /api/v1/gamification/create-test-checkpoint ─────────────────────────
    
    [AllowAnonymous]
    [HttpPost("gamification/create-test-checkpoint")]
    public async Task<IActionResult> CreateTestCheckpoint(CancellationToken ct)
    {
        var env = HttpContext.RequestServices.GetRequiredService<IHostEnvironment>();
        if (!env.IsDevelopment()) return NotFound("Only available in development environment.");

        // 500m gives the "Nhà của bạn" checkpoint a generous GPS tolerance so the user can
        // check-in from anywhere within a typical residential block. Combined with the
        // per-checkpoint effectiveRadius logic in CheckinService, the actual check-in
        // radius becomes 500m + GPS-accuracy-buffer.
        // If a "Nhà của bạn" checkpoint already exists from a previous run, update its
        // radius instead of creating duplicates.
        const int homeRadius = 500;
        const decimal homeLat = 21.022320622035508m;
        const decimal homeLng = 105.52057995771676m;
        const string homeName = "Nhà của bạn";

        var existing = await _uow.Checkpoints.Query()
            .FirstOrDefaultAsync(c => c.Name == homeName, ct);

        if (existing != null)
        {
            existing.UpdateRadius(homeRadius);
            await _uow.SaveChangesAsync(ct);
            return Ok(new { success = true, checkpointId = existing.Id, updated = true });
        }

        var cp = Domain.Entities.Checkpoint.Create(
            homeName, homeLat, homeLng, homeRadius, "Hà Nội", null, null);
        _uow.Checkpoints.Add(cp);
        await _uow.SaveChangesAsync(ct);
        return Ok(new { success = true, checkpointId = cp.Id, created = true });
    }

    // ── GET /api/v1/gamification/status ──────────────────────────────────────

    /// <summary>
    /// Returns the current traveler's full gamification profile.
    /// </summary>
    [HttpGet("gamification/status")]
    public async Task<IActionResult> GetStatus(CancellationToken ct)
    {
        var travelerId = (await GetCurrentTravelerAsync()).Id;
        var status = await _gamificationService.GetUserGamificationStatusAsync(travelerId, ct);

        // Hydrate HasDollBonus per stamp from the database
        var checkpointIds = status.Stamps.Select(s => s.CheckpointId).ToList();
        var stampBonusMap = await _uow.UserStamps.Query()
            .AsNoTracking()
            .Where(s => s.UserId == travelerId && checkpointIds.Contains(s.CheckpointId))
            .Select(s => new { s.CheckpointId, s.HasDollBonus })
            .ToDictionaryAsync(s => s.CheckpointId, s => s.HasDollBonus, ct);

        var stampDetails = status.Stamps.Select(s => new StampDetail
        {
            CheckpointId = s.CheckpointId,
            CheckpointName = s.CheckpointName,
            UnlockedAt = s.UnlockedAt,
            HasDollBonus = stampBonusMap.GetValueOrDefault(s.CheckpointId)
        }).ToList();

        // Hydrate owned dolls.
        // ImageUrl: prefer the physical token's image (if any) — otherwise fall
        // back to the parent Doll Product's image. This is the only place the
        // client sees the doll's photo, so we resolve it server-side to keep
        // the public payload clean.
        var ownedDolls = await _uow.DollTokens.Query()
            .AsNoTracking()
            .Where(t => t.UserId == travelerId && t.ClaimedAt != null && t.RevokedAt == null)
            .Join(
                _uow.Products.Query(),
                t => t.DollId,
                p => p.Id,
                (t, p) => new DollDetail
                {
                    Id = p.Id,
                    Region = p.Region,
                    ImageUrl = !string.IsNullOrEmpty(p.ImageUrl) ? p.ImageUrl : null,
                    ClaimedAt = t.ClaimedAt!.Value
                }
            )
            .OrderByDescending(d => d.ClaimedAt)
            .ToListAsync(ct);

        return Ok(new GamificationStatusResponse
        {
            TotalXp = status.TotalXp,
            CurrentLevel = status.CurrentLevel,
            CheckinsCount = status.CheckinsCount,
            StampsUnlocked = status.StampsUnlocked,
            BadgesEarned = status.BadgesEarned,
            NextLevelXp = status.NextLevelXp,
            Stamps = stampDetails,
            OwnedDolls = ownedDolls,
            MemberSince = CurrentTraveler.CreatedAt,
            FirstChatAt = await _db.ChatSessions.AsNoTracking()
                .Where(s => s.TravelerId == travelerId && s.TurnCount > 0)
                .MinAsync(s => (DateTime?)s.StartedAt, ct)
        });
    }

    /// <summary>Điểm cũ chưa gắn tỉnh (chỉ có chữ `region`) ⇒ suy mã tỉnh để vẫn hiện trên bản đồ.</summary>
    private static string? LegacyProvinceCode(string? region) => region?.Trim().ToLowerInvariant() switch
    {
        "hà nội" or "ha noi" or "hanoi" => "HN",
        "hồ chí minh" or "ho chi minh" or "tp.hcm" or "tp. hồ chí minh" => "HCM",
        "đà nẵng" or "da nang" => "DN",
        _ => null,
    };

    // ── GET /api/v1/gamification/checkpoints ─────────────────────────────────────

    /// <summary>
    /// Returns all active checkpoints, marking which ones the user has visited.
    /// </summary>
    [HttpGet("gamification/all-checkpoints")]
    public async Task<IActionResult> GetAllCheckpoints(CancellationToken ct)
    {
        var travelerId = (await GetCurrentTravelerAsync()).Id;

        var checkpoints = await _uow.Checkpoints.Query()
            .AsNoTracking()
            .Include(c => c.RegionEntity) // thiếu Include ⇒ ProvinceCode luôn null, bản đồ hộ chiếu trống
            .Where(c => c.IsActive)
            .ToListAsync(ct);

        var visitedIds = await _uow.UserStamps.Query()
            .AsNoTracking()
            .Where(s => s.UserId == travelerId)
            .Select(s => new { s.CheckpointId, s.HasDollBonus })
            .ToDictionaryAsync(s => s.CheckpointId, s => s.HasDollBonus, ct);

        // ── Compute the set of regions the user owns a Doll for ──
        // Join DollTokens (claimed by user) → Products (Doll only) → region.
        var regionsOwnedByDoll = await _uow.DollTokens.Query()
            .AsNoTracking()
            .Where(t => t.UserId == travelerId && t.RevokedAt == null)
            .Join(
                _uow.Products.Query().Where(p => p.ProductType == Domain.Enums.ProductType.Doll),
                t => t.DollId,
                p => p.Id,
                (t, p) => p.Region)
            .Distinct()
            .ToListAsync(ct);

        var result = checkpoints.Select(c => new NearbyGamificationCheckpointDto
        {
            Id = c.Id,
            Name = c.Name,
            NameVi = c.NameVi,
            Region = c.Region,
            Latitude = c.Latitude,
            Longitude = c.Longitude,
            DistanceMeters = 0, // Not applicable
            StoryAssetUrl = c.StoryAssetUrl,
            IsVisited = visitedIds.ContainsKey(c.Id),
            HasDollBonus = visitedIds.GetValueOrDefault(c.Id),
            RegionDollOwned = regionsOwnedByDoll.Contains(c.Region),
            ProvinceCode = c.RegionEntity?.ProvinceCode ?? LegacyProvinceCode(c.Region),
            RadiusMeters = c.Radius
        }).ToList();

        return Ok(new { checkpoints = result, count = result.Count });
    }

    // ── GET /api/v1/gamification/checkpoints/nearby ───────────────────────────

    /// <summary>
    /// Returns active checkpoints within the per-checkpoint radius + GPS accuracy buffer.
    /// </summary>
    [HttpGet("gamification/checkpoints/nearby")]
    public async Task<IActionResult> GetNearbyCheckpoints(
        [FromQuery] decimal lat,
        [FromQuery] decimal lng,
        [FromQuery] double? accuracy = null,
        CancellationToken ct = default)
    {
        if (lat < -90 || lat > 90)
            throw new ValidationException("Invalid latitude.");
        if (lng < -180 || lng > 180)
            throw new ValidationException("Invalid longitude.");

        var buffer = Math.Min(
            accuracy.GetValueOrDefault(50),
            Domain.Constants.GamificationConstants.MaxAccuracyBufferMeters);

        var travelerId = (await GetCurrentTravelerAsync()).Id;

        var checkpoints = await _uow.Checkpoints.Query()
            .AsNoTracking()
            .Where(c => c.IsActive)
            .ToListAsync(ct);

        // Get stamps already collected by this user
        var visitedIds = await _uow.UserStamps.Query()
            .AsNoTracking()
            .Where(s => s.UserId == travelerId)
            .Select(s => new { s.CheckpointId, s.HasDollBonus })
            .ToDictionaryAsync(s => s.CheckpointId, s => s.HasDollBonus, ct);

        var nearby = checkpoints
            .Select(c => new
            {
                Checkpoint = c,
                DistanceMeters = _geo.CalculateDistanceMeters(lat, lng, c.Latitude, c.Longitude)
            })
            .Where(x => x.DistanceMeters <= x.Checkpoint.Radius + buffer)
            .OrderBy(x => x.DistanceMeters)
            .Select(x => new NearbyGamificationCheckpointDto
            {
                Id = x.Checkpoint.Id,
                Name = x.Checkpoint.Name,
                NameVi = x.Checkpoint.NameVi,
                Region = x.Checkpoint.Region,
                Latitude = x.Checkpoint.Latitude,
                Longitude = x.Checkpoint.Longitude,
                DistanceMeters = x.DistanceMeters,
                StoryAssetUrl = x.Checkpoint.StoryAssetUrl,
                IsVisited = visitedIds.ContainsKey(x.Checkpoint.Id),
                HasDollBonus = visitedIds.GetValueOrDefault(x.Checkpoint.Id)
            })
            .ToList();

        return Ok(new { checkpoints = nearby, count = nearby.Count });
    }
}




