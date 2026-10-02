using Application.DTOs.Staff;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Domain.Constants;
using Infrastructure.Persistence;
using Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

public sealed class StaffAuthService : IStaffAuthService
{
    public static readonly TimeSpan AbsoluteLifetime = TimeSpan.FromHours(8);
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(5);
    private const int MaxChallengeAttempts = 5;

    // Hash giả để bỏ qua nhánh mật khẩu khi user không tồn tại — chống phân biệt thời gian phản hồi.
    private static readonly Lazy<string> DummyHash = new(() => PasswordHasher.Hash("timing-equalizer-not-a-real-password"));

    private sealed class Challenge
    {
        public Guid StaffId { get; init; }
        public string Purpose { get; init; } = "totp";      // "totp" | "enroll"
        public string? PendingSecret { get; init; }         // base32, chỉ khi enroll
        public int Attempts { get; set; }
    }

    private readonly ApplicationDbContext _db;
    private readonly IMemoryCache _cache;
    private readonly SecretProtector _protector;
    private readonly ILogger<StaffAuthService> _logger;

    public StaffAuthService(
        ApplicationDbContext db,
        IMemoryCache cache,
        SecretProtector protector,
        ILogger<StaffAuthService> logger)
    {
        _db = db;
        _cache = cache;
        _protector = protector;
        _logger = logger;
    }

    private static string ChallengeKey(string id) => "staff-challenge:" + id;

    public async Task<StaffLoginStep> BeginLoginAsync(string username, string password, string? ip, string? userAgent, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var uname = (username ?? "").Trim().ToLowerInvariant();
        var staff = await _db.AdminUsers.FirstOrDefaultAsync(a => a.Username == uname, ct);

        if (staff is null)
        {
            PasswordHasher.Verify(password, DummyHash.Value); // chống timing attack
            await WriteAuditAsync(staffId: null, staffUsername: uname, action: StaffAuditActions.LoginFailed, success: false, summary: "unknown user", ip: ip, userAgent: userAgent, ct: ct);
            throw new AppException("INVALID_CREDENTIALS", 401, "Invalid credentials.");
        }

        if (!staff.IsActive)
        {
            PasswordHasher.Verify(password, DummyHash.Value);
            await WriteAuditAsync(staffId: staff.Id, staffUsername: staff.Username, action: StaffAuditActions.LoginFailed, success: false, summary: "inactive", ip: ip, userAgent: userAgent, ct: ct);
            throw new AppException("INVALID_CREDENTIALS", 401, "Invalid credentials.");
        }

        if (staff.IsLockedOut(now))
        {
            PasswordHasher.Verify(password, DummyHash.Value);
            await WriteAuditAsync(staffId: staff.Id, staffUsername: staff.Username, action: StaffAuditActions.LoginLocked, success: false, ip: ip, userAgent: userAgent, ct: ct);
            throw new AppException("INVALID_CREDENTIALS", 401, "Invalid credentials.");
        }

        if (!PasswordHasher.Verify(password, staff.PasswordHash))
        {
            staff.RegisterFailedLogin(now);
            await _db.SaveChangesAsync(ct);
            var locked = staff.IsLockedOut(now);
            await WriteAuditAsync(staffId: staff.Id, staffUsername: staff.Username,
                action: locked ? StaffAuditActions.LoginLocked : StaffAuditActions.LoginFailed,
                success: false, ip: ip, userAgent: userAgent, ct: ct);
            throw new AppException("INVALID_CREDENTIALS", 401, "Invalid credentials.");
        }

        // Mật khẩu đúng — nâng cấp hash yếu (F-034) trước khi ghi log password_ok.
        if (PasswordHasher.NeedsRehash(staff.PasswordHash))
        {
            staff.UpgradePasswordHash(PasswordHasher.Hash(password));
            await _db.SaveChangesAsync(ct);
        }
        await WriteAuditAsync(staffId: staff.Id, staffUsername: staff.Username,
            action: StaffAuditActions.LoginPasswordOk, success: true, ip: ip, userAgent: userAgent, ct: ct);

        // Bước 2: TOTP nếu đã đăng ký, ngược lại đăng ký (enroll).
        var challengeId = StaffTokens.NewChallengeId();
        if (staff.TotpEnabled && !string.IsNullOrEmpty(staff.TotpSecretEnc))
        {
            _cache.Set(ChallengeKey(challengeId), new Challenge { StaffId = staff.Id, Purpose = "totp" }, ChallengeLifetime);
            return new StaffLoginStep("totp", challengeId);
        }
        else
        {
            var secret = Totp.GenerateSecret();
            _cache.Set(ChallengeKey(challengeId),
                new Challenge { StaffId = staff.Id, Purpose = "enroll", PendingSecret = secret },
                ChallengeLifetime);
            return new StaffLoginStep("enroll", challengeId,
                Totp.BuildOtpAuthUri(staff.Username, secret), secret);
        }
    }

    public async Task<StaffSessionIssued> CompleteTotpAsync(string challengeId, string code, string? ip, string? userAgent, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        if (!_cache.TryGetValue<Challenge>(ChallengeKey(challengeId), out var ch) || ch is null || ch.Purpose != "totp")
            throw new AppException("CHALLENGE_EXPIRED", 401, "Challenge expired or invalid.");

        var staff = await _db.AdminUsers.Include(s => s.StaffSessions)
            .FirstOrDefaultAsync(s => s.Id == ch.StaffId, ct);
        if (staff is null || !staff.IsActive || staff.IsLockedOut(now))
        {
            _cache.Remove(ChallengeKey(challengeId));
            throw new AppException("INVALID_CREDENTIALS", 401, "Invalid credentials.");
        }

        // Mã khôi phục (10 ký tự, có gạch) — dùng 1 lần.
        var normalized = code?.Trim() ?? string.Empty;
        if (normalized.Length == 11 && normalized[5] == '-')
        {
            var codeHash = StaffTokens.Sha256Hex(StaffTokens.NormalizeRecoveryCode(normalized));
            var recovery = await _db.Set<StaffRecoveryCode>()
                .FirstOrDefaultAsync(r => r.StaffId == staff.Id && r.CodeHash == codeHash && r.UsedAt == null, ct);
            if (recovery is not null)
            {
                recovery.MarkUsed(now);
                _cache.Remove(ChallengeKey(challengeId));
                staff.RegisterSuccessfulLogin(now);
                await _db.SaveChangesAsync(ct);
                await WriteAuditAsync(staffId: staff.Id, staffUsername: staff.Username,
                    action: StaffAuditActions.RecoveryUsed, success: true, ip: ip, userAgent: userAgent, ct: ct);
                var (raw, expires) = await IssueSessionAsync(staff, ip, userAgent, ct);
                await WriteAuditAsync(staffId: staff.Id, staffUsername: staff.Username,
                    action: StaffAuditActions.LoginTwoFactorOk, success: true, ip: ip, userAgent: userAgent, ct: ct);
                return new StaffSessionIssued(raw, expires, await GetMeAsync(staff.Id, Guid.Empty, ct), null);
            }
        }

        if (string.IsNullOrEmpty(staff.TotpSecretEnc))
        {
            _cache.Remove(ChallengeKey(challengeId));
            throw new AppException("INVALID_2FA_CODE", 401, "Invalid 2FA code.");
        }
        byte[] key;
        try { key = Base32.Decode(_protector.Unprotect(staff.TotpSecretEnc)); }
        catch { key = Array.Empty<byte>(); }

        var step = Totp.Verify(key, code, now, staff.TotpLastStep);
        if (step is null || !staff.TryUseTotpStep(step.Value))
        {
            ch.Attempts++;
            staff.RegisterFailedLogin(now);
            await _db.SaveChangesAsync(ct);
            await WriteAuditAsync(staffId: staff.Id, staffUsername: staff.Username,
                action: StaffAuditActions.LoginTwoFactorFailed, success: false, ip: ip, userAgent: userAgent, ct: ct);
            if (ch.Attempts >= MaxChallengeAttempts || staff.IsLockedOut(now))
                _cache.Remove(ChallengeKey(challengeId));
            throw new AppException("INVALID_2FA_CODE", 401, "Invalid 2FA code.");
        }

        _cache.Remove(ChallengeKey(challengeId));
        staff.RegisterSuccessfulLogin(now);
        await _db.SaveChangesAsync(ct);
        await WriteAuditAsync(staffId: staff.Id, staffUsername: staff.Username,
            action: StaffAuditActions.LoginTwoFactorOk, success: true, ip: ip, userAgent: userAgent, ct: ct);
        var (raw2, expires2) = await IssueSessionAsync(staff, ip, userAgent, ct);
        return new StaffSessionIssued(raw2, expires2, await GetMeAsync(staff.Id, Guid.Empty, ct), null);
    }

    public async Task<StaffSessionIssued> CompleteEnrollAsync(string challengeId, string code, string? ip, string? userAgent, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        if (!_cache.TryGetValue<Challenge>(ChallengeKey(challengeId), out var ch) || ch is null || ch.Purpose != "enroll" || string.IsNullOrEmpty(ch.PendingSecret))
            throw new AppException("CHALLENGE_EXPIRED", 401, "Challenge expired or invalid.");

        var staff = await _db.AdminUsers.Include(s => s.StaffSessions)
            .FirstOrDefaultAsync(s => s.Id == ch.StaffId, ct);
        if (staff is null || !staff.IsActive || staff.IsLockedOut(now))
        {
            _cache.Remove(ChallengeKey(challengeId));
            throw new AppException("INVALID_CREDENTIALS", 401, "Invalid credentials.");
        }

        byte[] key = Base32.Decode(ch.PendingSecret);
        var step = Totp.Verify(key, code, now, lastUsedStep: null);
        if (step is null)
        {
            ch.Attempts++;
            staff.RegisterFailedLogin(now);
            await _db.SaveChangesAsync(ct);
            await WriteAuditAsync(staffId: staff.Id, staffUsername: staff.Username,
                action: StaffAuditActions.LoginTwoFactorFailed, success: false, ip: ip, userAgent: userAgent, ct: ct);
            if (ch.Attempts >= MaxChallengeAttempts || staff.IsLockedOut(now))
                _cache.Remove(ChallengeKey(challengeId));
            throw new AppException("INVALID_2FA_CODE", 401, "Invalid 2FA code.");
        }

        // Bật 2FA: mã hoá secret, set bước vừa dùng, xoá mã khôi phục cũ, sinh 10 mã mới.
        staff.EnableTotp(_protector.Protect(ch.PendingSecret), step.Value, now);

        var oldCodes = await _db.Set<StaffRecoveryCode>().Where(r => r.StaffId == staff.Id).ToListAsync(ct);
        if (oldCodes.Count > 0)
        {
            _db.Set<StaffRecoveryCode>().RemoveRange(oldCodes);
        }
        var recoveryCodes = new List<string>();
        foreach (var _ in Enumerable.Range(0, 10))
        {
            var codePlain = StaffTokens.NewRecoveryCode();
            recoveryCodes.Add(codePlain);
            _db.Set<StaffRecoveryCode>().Add(StaffRecoveryCode.Create(staff.Id,
                StaffTokens.Sha256Hex(StaffTokens.NormalizeRecoveryCode(codePlain))));
        }

        _cache.Remove(ChallengeKey(challengeId));
        staff.RegisterSuccessfulLogin(now);
        await _db.SaveChangesAsync(ct);

        await WriteAuditAsync(staffId: staff.Id, staffUsername: staff.Username,
            action: StaffAuditActions.LoginTwoFactorEnrolled, success: true, ip: ip, userAgent: userAgent, ct: ct);
        var (raw, expires) = await IssueSessionAsync(staff, ip, userAgent, ct);
        return new StaffSessionIssued(raw, expires, await GetMeAsync(staff.Id, Guid.Empty, ct), recoveryCodes);
    }

    private async Task<(string raw, DateTime expires)> IssueSessionAsync(AdminUser staff, string? ip, string? userAgent, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var raw = StaffTokens.NewSessionToken();
        var session = StaffSession.Create(staff.Id, StaffTokens.Sha256Hex(raw), now, AbsoluteLifetime, ip, userAgent);
        _db.StaffSessions.Add(session);
        await _db.SaveChangesAsync(ct);
        return (raw, session.ExpiresAt);
    }

    public async Task<StaffPrincipalInfo?> ValidateSessionAsync(string rawToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(rawToken)) return null;
        var hash = StaffTokens.Sha256Hex(rawToken);
        var now = DateTime.UtcNow;
        var session = await _db.StaffSessions
            .Include(s => s.Staff)
            .FirstOrDefaultAsync(s => s.TokenHash == hash, ct);
        if (session is null || session.Staff is null) return null;
        var staff = session.Staff;
        if (!session.IsActive(now, IdleTimeout) || !staff.IsActive) return null;
        if (session.Touch(now)) await _db.SaveChangesAsync(ct);
        return new StaffPrincipalInfo(staff.Id, session.Id, staff.Username,
            staff.Role.ToString(), staff.MustChangePassword, session.ExpiresAt);
    }

    public async Task<StaffMe> GetMeAsync(Guid staffId, Guid sessionId, CancellationToken ct)
    {
        var staff = await _db.AdminUsers.FirstOrDefaultAsync(s => s.Id == staffId, ct)
            ?? throw new AppException("NOT_FOUND", 404, "Staff not found.");
        var expires = sessionId == Guid.Empty
            ? DateTime.UtcNow.Add(AbsoluteLifetime)
            : (await _db.StaffSessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct))?.ExpiresAt
              ?? DateTime.UtcNow.Add(AbsoluteLifetime);
        return new StaffMe(
            staff.Id, staff.Username, staff.DisplayName, staff.Email,
            staff.Role.ToString(), staff.MustChangePassword, staff.TotpEnabled, expires);
    }

    public async Task LogoutAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await _db.StaffSessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct);
        if (session is null) return;
        session.Revoke("logout", DateTime.UtcNow);
        await _db.SaveChangesAsync(ct);
        var staff = await _db.AdminUsers.FirstOrDefaultAsync(s => s.Id == session.StaffId, ct);
        await WriteAuditAsync(staffId: session.StaffId, staffUsername: staff?.Username,
            action: StaffAuditActions.Logout, success: true, ct: ct);
    }

    public async Task ChangePasswordAsync(Guid staffId, Guid currentSessionId, string currentPassword, string newPassword, CancellationToken ct)
    {
        var staff = await _db.AdminUsers.FirstOrDefaultAsync(s => s.Id == staffId, ct)
            ?? throw new AppException("NOT_FOUND", 404, "Staff not found.");

        if (!PasswordHasher.Verify(currentPassword, staff.PasswordHash))
            throw new AppException("WRONG_CURRENT_PASSWORD", 400, "Current password is incorrect.");

        var policyError = AdminUser.ValidatePassword(newPassword, staff.Username);
        object? details = policyError is null ? null : new { reason = policyError };
        if (policyError is not null)
            throw new AppException("PASSWORD_TOO_WEAK", 400, "Password does not meet policy.", details);

        if (PasswordHasher.Verify(newPassword, staff.PasswordHash))
            throw new AppException("PASSWORD_TOO_WEAK", 400, "Password does not meet policy.",
                new { reason = "must differ from current password" });

        var now = DateTime.UtcNow;
        staff.ChangePassword(PasswordHasher.Hash(newPassword), now);
        await _db.SaveChangesAsync(ct);

        // Thu hồi mọi phiên KHÁC của staff (giữ phiên hiện tại).
        await RevokeAllSessionsAsync(staffId, "password-changed", currentSessionId, ct);
        await WriteAuditAsync(staffId: staff.Id, staffUsername: staff.Username,
            action: StaffAuditActions.PasswordChanged, success: true, ct: ct);
    }

    public async Task<IReadOnlyList<StaffSessionDto>> ListSessionsAsync(Guid staffId, Guid currentSessionId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var sessions = await _db.StaffSessions
            .Where(s => s.StaffId == staffId && s.RevokedAt == null && s.ExpiresAt > now)
            .OrderByDescending(s => s.LastSeenAt)
            .ToListAsync(ct);
        return sessions.Select(s => new StaffSessionDto(
            s.Id, s.CreatedAt, s.LastSeenAt, s.ExpiresAt, s.Ip, s.UserAgent, s.Id == currentSessionId)).ToList();
    }

    public async Task RevokeSessionAsync(Guid staffId, Guid sessionId, string reason, CancellationToken ct)
    {
        var session = await _db.StaffSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.StaffId == staffId, ct);
        if (session is null)
            throw new AppException("NOT_FOUND", 404, "Session not found.");
        var now = DateTime.UtcNow;
        session.Revoke(reason, now);
        await _db.SaveChangesAsync(ct);
        var staff = await _db.AdminUsers.FirstOrDefaultAsync(s => s.Id == staffId, ct);
        await WriteAuditAsync(staffId: staffId, staffUsername: staff?.Username,
            action: StaffAuditActions.SessionRevoked, success: true,
            entityType: "staff_session", entityId: sessionId.ToString(), ct: ct);
    }

    public async Task<int> RevokeAllSessionsAsync(Guid staffId, string reason, Guid? exceptSessionId, CancellationToken ct)
    {
        var sessions = await _db.StaffSessions
            .Where(s => s.StaffId == staffId && s.RevokedAt == null)
            .Where(s => exceptSessionId == null || s.Id != exceptSessionId.Value)
            .ToListAsync(ct);
        var now = DateTime.UtcNow;
        foreach (var s in sessions) s.Revoke(reason, now);
        await _db.SaveChangesAsync(ct);
        return sessions.Count;
    }

    public async Task<IReadOnlyList<string>> RegenerateRecoveryCodesAsync(Guid staffId, string totpCode, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var staff = await _db.AdminUsers.FirstOrDefaultAsync(s => s.Id == staffId, ct)
            ?? throw new AppException("NOT_FOUND", 404, "Staff not found.");
        if (!staff.TotpEnabled || string.IsNullOrEmpty(staff.TotpSecretEnc))
            throw new AppException("INVALID_2FA_CODE", 401, "Invalid 2FA code.");

        byte[] key;
        try { key = Base32.Decode(_protector.Unprotect(staff.TotpSecretEnc)); }
        catch { key = Array.Empty<byte>(); }
        var step = Totp.Verify(key, totpCode, now, staff.TotpLastStep);
        if (step is null || !staff.TryUseTotpStep(step.Value))
            throw new AppException("INVALID_2FA_CODE", 401, "Invalid 2FA code.");

        var old = await _db.Set<StaffRecoveryCode>().Where(r => r.StaffId == staffId).ToListAsync(ct);
        if (old.Count > 0) _db.Set<StaffRecoveryCode>().RemoveRange(old);

        var codes = new List<string>();
        foreach (var _ in Enumerable.Range(0, 10))
        {
            var c = StaffTokens.NewRecoveryCode();
            codes.Add(c);
            _db.Set<StaffRecoveryCode>().Add(StaffRecoveryCode.Create(staffId,
                StaffTokens.Sha256Hex(StaffTokens.NormalizeRecoveryCode(c))));
        }
        await _db.SaveChangesAsync(ct);
        await WriteAuditAsync(staffId: staffId, staffUsername: staff.Username,
            action: StaffAuditActions.RecoveryRegenerated, success: true, ct: ct);
        return codes;
    }

    private Task WriteAuditAsync(
        Guid? staffId, string? staffUsername, string action, bool success,
        string? entityType = null, string? entityId = null, string? summary = null,
        string? ip = null, string? userAgent = null,
        CancellationToken ct = default)
    {
        _db.StaffAuditLogs.Add(StaffAuditLog.Create(
            staffId, staffUsername ?? "unknown", action, success,
            entityType, entityId, summary, ip, userAgent));
        return _db.SaveChangesAsync(ct);
    }
}