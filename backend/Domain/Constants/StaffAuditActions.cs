namespace Domain.Constants;

/// <summary>Tập hằng số cho action trong staff_audit_logs (01-CONTRACTS B.5).</summary>
public static class StaffAuditActions
{
    // Auth
    public const string LoginPasswordOk = "login.password_ok";
    public const string LoginFailed = "login.failed";
    public const string LoginLocked = "login.locked";
    public const string LoginTwoFactorOk = "login.2fa_ok";
    public const string LoginTwoFactorFailed = "login.2fa_failed";
    public const string LoginTwoFactorEnrolled = "login.2fa_enrolled";
    public const string Logout = "logout";

    // Password / 2FA
    public const string PasswordChanged = "password.changed";
    public const string SessionRevoked = "session.revoked";
    public const string RecoveryRegenerated = "recovery.regenerated";
    public const string RecoveryUsed = "recovery.used";

    // Staff CRUD (Admin quản nhân viên)
    public const string StaffCreated = "staff.created";
    public const string StaffUpdated = "staff.updated";
    public const string StaffPasswordReset = "staff.password_reset";
    public const string StaffTwoFactorReset = "staff.2fa_reset";

    // User CRUD (Admin quản người dùng)
    public const string UserCreated = "user.created";
    public const string UserUpdated = "user.updated";
    public const string UserLocked = "user.locked";
    public const string UserUnlocked = "user.unlocked";
    public const string UserDeleted = "user.deleted";
    public const string UserRestored = "user.restored";
    public const string UserAnonymized = "user.anonymized";
    public const string UserVerified = "user.verified";
    public const string UserSessionsRevoked = "user.sessions_revoked";
    public const string UserResetSent = "user.reset_sent";
    public const string UserPremiumGranted = "user.premium_granted";
    public const string UserPremiumRevoked = "user.premium_revoked";
    public const string UserVerificationSent = "user.verification_sent";
    public const string UserDollDetached = "user.doll_detached";

    // Catalog (Manager)
    public const string ProductCreated = "product.created";
    public const string ProductUpdated = "product.updated";
    public const string ProductDeleted = "product.deleted";

    // Models 3D (Manager)
    public const string ModelCreated = "model.created";
    public const string ModelUpdated = "model.updated";
    public const string ModelDeleted = "model.deleted";
    public const string ModelFileUploaded = "model.file_uploaded";
    public const string DollModelLinked = "doll.model_linked";

    // Tokens (Manager)
    public const string TokensGenerated = "tokens.generated";
    public const string TokenRevoked = "token.revoked";
    public const string QrImported = "qr.import";

    // Regions / Checkpoints (Manager)
    public const string RegionCreated = "region.created";
    public const string RegionUpdated = "region.updated";
    public const string RegionDeleted = "region.deleted";
    public const string CheckpointCreated = "checkpoint.created";
    public const string CheckpointUpdated = "checkpoint.updated";
    public const string CheckpointDeleted = "checkpoint.deleted";

    // Request workflow (cả 2 role)
    public const string RequestStatus = "request.status";
    public const string RequestAssigned = "request.assigned";
    public const string RequestNote = "request.note";

    // Thanh toán Premium (Manager) — V4-20
    public const string PaymentManualGrant = "payment.manual_grant";
    public const string PaymentMarkRefunded = "payment.mark_refunded";
    public const string PaymentResolveEvent = "payment.resolve_event";
}