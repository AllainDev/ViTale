using Domain.Entities;
using Domain.Enums;
using System.Text.Json;
using Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Traveler> Travelers => Set<Traveler>();
    public DbSet<PassportAccount> PassportAccounts => Set<PassportAccount>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Character> Characters => Set<Character>();
    public DbSet<Checkpoint> Checkpoints => Set<Checkpoint>();
    public DbSet<StoryChapter> StoryChapters => Set<StoryChapter>();
    public DbSet<CheckinRecord> CheckinRecords => Set<CheckinRecord>();
    public DbSet<Stamp> Stamps => Set<Stamp>();
    public DbSet<Badge> Badges => Set<Badge>();

    public DbSet<Region> Regions => Set<Region>();
    public DbSet<Partner> Partners => Set<Partner>();
    public DbSet<Voucher> Vouchers => Set<Voucher>();
    public DbSet<TravelerVoucher> TravelerVouchers => Set<TravelerVoucher>();
    public DbSet<ChatSession> ChatSessions => Set<ChatSession>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<Translation> Translations => Set<Translation>();
    // CollectionItem removed — catalog data is now stored directly on Product.
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<DollToken> DollTokens => Set<DollToken>();
    public DbSet<UserGamificationProfile> UserGamificationProfiles => Set<UserGamificationProfile>();
    public DbSet<XpTransaction> XpTransactions => Set<XpTransaction>();
    public DbSet<UserStamp> UserStamps => Set<UserStamp>();
    public DbSet<UserBadge> UserBadges => Set<UserBadge>();
    public DbSet<HanoiKnowledge> HanoiKnowledges => Set<HanoiKnowledge>();
    public DbSet<FoodPlace> FoodPlaces => Set<FoodPlace>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AppErrorLog> AppErrorLogs => Set<AppErrorLog>();
    public DbSet<StaffSession> StaffSessions => Set<StaffSession>();
    public DbSet<StaffRecoveryCode> StaffRecoveryCodes => Set<StaffRecoveryCode>();
    public DbSet<StaffAuditLog> StaffAuditLogs => Set<StaffAuditLog>();
    public DbSet<HealthSnapshot> HealthSnapshots => Set<HealthSnapshot>();
    public DbSet<JobRun> JobRuns => Set<JobRun>();
    public DbSet<HealthCounter> HealthCounters => Set<HealthCounter>();
    public DbSet<CustomerRequest> CustomerRequests => Set<CustomerRequest>();
    public DbSet<CustomerRequestEvent> CustomerRequestEvents => Set<CustomerRequestEvent>();
    public DbSet<GuestChatUsage> GuestChatUsages => Set<GuestChatUsage>();
    public DbSet<DollTokenBatch> DollTokenBatches => Set<DollTokenBatch>();
    public DbSet<DollTokenEvent> DollTokenEvents => Set<DollTokenEvent>();
    public DbSet<ClaimFailure> ClaimFailures => Set<ClaimFailure>();
    public DbSet<QrImportPreview> QrImportPreviews => Set<QrImportPreview>();
    public DbSet<ChatDailyUsage> ChatDailyUsages => Set<ChatDailyUsage>();
    public DbSet<ChatQuotaUsage> ChatQuotaUsages => Set<ChatQuotaUsage>();
    public DbSet<PremiumSubscription> PremiumSubscriptions => Set<PremiumSubscription>();
    public DbSet<ChatIpAccount> ChatIpAccounts => Set<ChatIpAccount>();
    public DbSet<AnalyticsEvent> AnalyticsEvents => Set<AnalyticsEvent>();
    public DbSet<EmailSendLog> EmailSendLogs => Set<EmailSendLog>();
    public DbSet<PaymentOrder> PaymentOrders => Set<PaymentOrder>();
    public DbSet<PaymentEvent> PaymentEvents => Set<PaymentEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ── Traveler ──────────────────────────────────────────
        modelBuilder.Entity<Traveler>(e =>
        {
            e.ToTable("travelers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AnonymousId).HasColumnName("anonymous_id");
            e.Property(x => x.LinkedAccountId).HasColumnName("linked_account_id");
            e.Property(x => x.Preferences).HasColumnName("preferences").HasColumnType("jsonb");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.ActiveDollId).HasColumnName("active_doll_id");

            e.HasIndex(x => x.AnonymousId).IsUnique().HasDatabaseName("idx_travelers_anonymous_id");
            e.HasOne<PassportAccount>().WithMany().HasForeignKey(x => x.LinkedAccountId)
             .IsRequired(false).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<Product>().WithMany().HasForeignKey(x => x.ActiveDollId)
             .IsRequired(false).OnDelete(DeleteBehavior.SetNull);
        });

        // ── PassportAccount ───────────────────────────────────
        modelBuilder.Entity<PassportAccount>(e =>
        {
            e.ToTable("passport_accounts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AvatarKey).HasColumnName("avatar_key").HasMaxLength(200);
            e.Property(x => x.OAuthProvider).HasColumnName("oauth_provider")
             .HasConversion(
                v => v.HasValue ? v.Value.ToString() : null,
                v => v != null ? Enum.Parse<OAuthProvider>(v) : (OAuthProvider?)null);
            e.Property(x => x.OAuthUserId).HasColumnName("oauth_user_id");
            e.Property(x => x.Email).HasColumnName("email").IsRequired();
            e.Property(x => x.PasswordHash).HasColumnName("password_hash");
            e.Property(x => x.FullName).HasColumnName("full_name");
            e.Property(x => x.IsEmailVerified).HasColumnName("is_email_verified").HasDefaultValue(false);
            e.Property(x => x.EmailVerificationToken).HasColumnName("email_verification_token");
            e.Property(x => x.EmailVerificationTokenExpiresAt).HasColumnName("email_verification_token_expires_at");
            e.Property(x => x.PasswordResetToken).HasColumnName("password_reset_token");
            e.Property(x => x.PasswordResetTokenExpiresAt).HasColumnName("password_reset_token_expires_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.IsLocked).HasColumnName("is_locked").HasDefaultValue(false);
            e.Property(x => x.LockReason).HasColumnName("lock_reason").HasMaxLength(300);
            e.Property(x => x.LockedAt).HasColumnName("locked_at");
            e.Property(x => x.DeletedAt).HasColumnName("deleted_at");
            e.Property(x => x.AnonymizedAt).HasColumnName("anonymized_at");
            e.HasIndex(x => x.DeletedAt).HasDatabaseName("idx_passport_accounts_deleted_at");
            e.Property(x => x.LastLoginAt).HasColumnName("last_login_at");

            e.HasIndex(x => new { x.OAuthProvider, x.OAuthUserId })
             .HasDatabaseName("idx_passport_accounts_provider_uid");
            e.HasIndex(x => x.Email).IsUnique()
             .HasDatabaseName("idx_passport_accounts_email");
            e.HasIndex(x => x.EmailVerificationToken)
             .HasDatabaseName("idx_passport_accounts_email_verification_token");
            e.HasIndex(x => x.PasswordResetToken)
             .HasDatabaseName("idx_passport_accounts_password_reset_token");
        });

        // ── AdminUser ─────────────────────────────────────────
        // V03: mở rộng đủ cột theo 01-CONTRACTS B.2 (role, 2FA, khoá đăng nhập…).
        modelBuilder.Entity<AdminUser>(e =>
        {
            e.ToTable("admin_users", t => t.HasCheckConstraint(
                "ck_admin_users_role", "role in ('Admin','Manager')"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(x => x.Username).HasColumnName("username").IsRequired();
            e.Property(x => x.DisplayName).HasColumnName("display_name").IsRequired();
            e.Property(x => x.Email).HasColumnName("email");
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").IsRequired();
            e.Property(x => x.Role).HasColumnName("role").IsRequired()
             .HasConversion(v => v.ToString(), v => Enum.Parse<StaffRole>(v))
             .HasDefaultValue(StaffRole.Admin);
            e.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            e.Property(x => x.MustChangePassword).HasColumnName("must_change_password").HasDefaultValue(false);
            e.Property(x => x.FailedLoginCount).HasColumnName("failed_login_count").HasDefaultValue(0);
            e.Property(x => x.LockoutUntil).HasColumnName("lockout_until");
            e.Property(x => x.TotpSecretEnc).HasColumnName("totp_secret_enc");
            e.Property(x => x.TotpEnabledAt).HasColumnName("totp_enabled_at");
            e.Property(x => x.TotpLastStep).HasColumnName("totp_last_step");
            e.Property(x => x.LastLoginAt).HasColumnName("last_login_at");
            e.Property(x => x.PasswordChangedAt).HasColumnName("password_changed_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired()
             .HasDefaultValueSql("now()");

            e.Ignore(x => x.TotpEnabled);  // computed property — không map cột

            e.HasIndex(x => x.Username).IsUnique().HasDatabaseName("idx_admin_users_username");
            e.HasIndex(x => x.Email).IsUnique()
             .HasDatabaseName("idx_admin_users_email")
             .HasFilter("email IS NOT NULL");

            // V04: khai báo navigation sang StaffSession/StaffRecoveryCode dùng FK đã có sẵn
            // (staff_id) + cascade như đã định nghĩa trong StaffAccountsAndRoles.
            e.HasMany(x => x.StaffSessions)
             .WithOne(s => s.Staff!)
             .HasForeignKey(s => s.StaffId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.RecoveryCodes)
             .WithOne(r => r.Staff!)
             .HasForeignKey(r => r.StaffId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── StaffSession (01-CONTRACTS B.4) ───────────────────────
        modelBuilder.Entity<StaffSession>(e =>
        {
            e.ToTable("staff_sessions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(x => x.StaffId).HasColumnName("staff_id").IsRequired();
            e.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            e.Property(x => x.LastSeenAt).HasColumnName("last_seen_at").IsRequired();
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at").IsRequired();
            e.Property(x => x.Ip).HasColumnName("ip").HasMaxLength(64);
            e.Property(x => x.UserAgent).HasColumnName("user_agent").HasMaxLength(512);
            e.Property(x => x.RevokedAt).HasColumnName("revoked_at");
            e.Property(x => x.RevokeReason).HasColumnName("revoke_reason");

            e.HasIndex(x => x.TokenHash).IsUnique().HasDatabaseName("idx_staff_sessions_token_hash");
            e.HasIndex(x => x.StaffId).HasDatabaseName("idx_staff_sessions_staff_id");
            e.HasIndex(x => x.ExpiresAt).HasDatabaseName("idx_staff_sessions_expires_at");

            // V04: FK → AdminUser đã khai báo ở AdminUser block (HasMany x.StaffSessions).
            // KHÔNG khai báo thêm HasOne ở đây (sẽ tạo shadow FK trùng).
        });

        // ── StaffRecoveryCode (01-CONTRACTS B.3) ─────────────────
        modelBuilder.Entity<StaffRecoveryCode>(e =>
        {
            e.ToTable("staff_recovery_codes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(x => x.StaffId).HasColumnName("staff_id").IsRequired();
            e.Property(x => x.CodeHash).HasColumnName("code_hash").HasMaxLength(64).IsRequired();
            e.Property(x => x.UsedAt).HasColumnName("used_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

            // V04: FK → AdminUser đã khai báo ở AdminUser block (HasMany x.RecoveryCodes).
            // KHÔNG khai báo thêm HasOne ở đây (sẽ tạo shadow FK trùng).
        });

        // ── StaffAuditLog (01-CONTRACTS B.5) — KHÔNG FK ───────────
        modelBuilder.Entity<StaffAuditLog>(e =>
        {
            e.ToTable("staff_audit_logs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(x => x.StaffId).HasColumnName("staff_id");
            e.Property(x => x.StaffUsername).HasColumnName("staff_username");
            e.Property(x => x.Action).HasColumnName("action").IsRequired();
            e.Property(x => x.EntityType).HasColumnName("entity_type");
            e.Property(x => x.EntityId).HasColumnName("entity_id");
            e.Property(x => x.Summary).HasColumnName("summary");
            e.Property(x => x.Success).HasColumnName("success").IsRequired();
            e.Property(x => x.Ip).HasColumnName("ip").HasMaxLength(64);
            e.Property(x => x.UserAgent).HasColumnName("user_agent").HasMaxLength(512);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

            e.HasIndex(x => x.CreatedAt).IsDescending().HasDatabaseName("idx_staff_audit_logs_created_at");
            e.HasIndex(x => x.StaffId).HasDatabaseName("idx_staff_audit_logs_staff_id");
            e.HasIndex(x => x.Action).HasDatabaseName("idx_staff_audit_logs_action");
        });

        // ── CustomerRequest (01-CONTRACTS B.10, V13) ──────────
        modelBuilder.Entity<CustomerRequest>(e =>
        {
            e.ToTable("customer_requests");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(x => x.Code).HasColumnName("code").IsRequired();
            e.Property(x => x.Type).HasColumnName("type").IsRequired().HasConversion<string>();
            e.Property(x => x.Status).HasColumnName("status").IsRequired().HasConversion<string>();
            e.Property(x => x.Name).HasColumnName("name").IsRequired().HasMaxLength(100);
            e.Property(x => x.Email).HasColumnName("email").IsRequired().HasMaxLength(254);
            e.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(32);
            e.Property(x => x.ContactChannel).HasColumnName("contact_channel").IsRequired();
            e.Property(x => x.Language).HasColumnName("language").IsRequired();
            e.Property(x => x.Message).HasColumnName("message").IsRequired().HasMaxLength(4000);
            e.Property(x => x.ProductId).HasColumnName("product_id");
            e.Property(x => x.Quantity).HasColumnName("quantity");
            e.Property(x => x.DeliveryPlace).HasColumnName("delivery_place").HasMaxLength(300);
            e.Property(x => x.DesiredDate).HasColumnName("desired_date");
            e.Property(x => x.AccountEmail).HasColumnName("account_email").HasMaxLength(254);
            e.Property(x => x.TravelerId).HasColumnName("traveler_id");
            e.Property(x => x.AssigneeStaffId).HasColumnName("assignee_staff_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();
            e.Property(x => x.ClosedAt).HasColumnName("closed_at");

            e.HasIndex(x => x.Code).IsUnique().HasDatabaseName("idx_customer_requests_code");
            e.HasIndex(x => new { x.Type, x.Status, x.CreatedAt })
             .IsDescending(false, false, true).HasDatabaseName("idx_customer_requests_type_status_created");
            e.HasIndex(x => x.AssigneeStaffId).HasDatabaseName("idx_customer_requests_assignee");
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId)
             .IsRequired(false).OnDelete(DeleteBehavior.SetNull);
        });

        // ── CustomerRequestEvent (01-CONTRACTS B.11, V13) ─────
        modelBuilder.Entity<CustomerRequestEvent>(e =>
        {
            e.ToTable("customer_request_events");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(x => x.RequestId).HasColumnName("request_id").IsRequired();
            e.Property(x => x.StaffId).HasColumnName("staff_id");
            e.Property(x => x.Kind).HasColumnName("kind").IsRequired();
            e.Property(x => x.FromStatus).HasColumnName("from_status");
            e.Property(x => x.ToStatus).HasColumnName("to_status");
            e.Property(x => x.Body).HasColumnName("body").HasMaxLength(4000);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

            e.HasIndex(x => new { x.RequestId, x.CreatedAt }).HasDatabaseName("idx_customer_request_events_request_created");
            e.HasOne<CustomerRequest>().WithMany().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
        });

        // ── Product ───────────────────────────────────────────
        // A Product serves as both the customer-facing catalog item AND the
        // gamification entity. Products of type Doll can be linked to a 3D Character
        // model and have QR DollTokens. All products appear in the customer catalog.
        modelBuilder.Entity<Product>(e =>
        {
            e.ToTable("products");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");

            // Catalog display fields
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.Material).HasColumnName("material");
            e.Property(x => x.Price).HasColumnName("price");
            e.Property(x => x.IsHighlight).HasColumnName("is_highlight").HasDefaultValue(false);
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted").HasDefaultValue(false);

            // Classification fields
            e.Property(x => x.Sku).HasColumnName("sku").IsRequired(false);
            e.Property(x => x.ProductType).HasColumnName("product_type")
             .HasConversion(v => v.ToString(), v => Enum.Parse<ProductType>(v));
            e.Property(x => x.Region).HasColumnName("region");
            e.Property(x => x.RegionId).HasColumnName("region_id").IsRequired(false);
            e.Property(x => x.ImageUrl).HasColumnName("image_url").IsRequired(false);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            // Doll detail page (D10)
            e.Property(x => x.Slug).HasColumnName("slug").HasMaxLength(Product.MaxSlugLength).IsRequired(false);
            e.Property(x => x.NameVi).HasColumnName("name_vi").HasMaxLength(120).IsRequired(false);
            e.Property(x => x.SubtitleEn).HasColumnName("subtitle_en").HasMaxLength(160).IsRequired(false);
            e.Property(x => x.SubtitleVi).HasColumnName("subtitle_vi").HasMaxLength(160).IsRequired(false);
            e.Property(x => x.DescriptionVi).HasColumnName("description_vi").IsRequired(false);
            e.Property(x => x.StoryEn).HasColumnName("story_en").IsRequired(false);
            e.Property(x => x.StoryVi).HasColumnName("story_vi").IsRequired(false);
            e.Property(x => x.StampText).HasColumnName("stamp_text").HasMaxLength(Product.MaxStampTextLength).IsRequired(false);
            e.Property(x => x.MaterialVi).HasColumnName("material_vi").HasMaxLength(120).IsRequired(false);
            e.Property(x => x.CareEn).HasColumnName("care_en").IsRequired(false);
            e.Property(x => x.CareVi).HasColumnName("care_vi").IsRequired(false);
            e.Property(x => x.HeightCm).HasColumnName("height_cm").HasPrecision(5, 1).IsRequired(false);
            e.Property(x => x.WeightGrams).HasColumnName("weight_grams").IsRequired(false);
            e.Property(x => x.OutfitEn).HasColumnName("outfit_en").HasColumnType("jsonb")
             .HasConversion(JsonListConverter<OutfitItem>(), JsonListComparer<OutfitItem>())
             .HasDefaultValueSql("'[]'::jsonb").IsRequired();
            e.Property(x => x.OutfitVi).HasColumnName("outfit_vi").HasColumnType("jsonb")
             .HasConversion(JsonListConverter<OutfitItem>(), JsonListComparer<OutfitItem>())
             .HasDefaultValueSql("'[]'::jsonb").IsRequired();
            e.Property(x => x.Accessories).HasColumnName("accessories").HasColumnType("jsonb")
             .HasConversion(JsonListConverter<LocalizedText>(), JsonListComparer<LocalizedText>())
             .HasDefaultValueSql("'[]'::jsonb").IsRequired();

            e.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("idx_products_slug")
             .HasFilter("slug IS NOT NULL");

            e.HasMany(x => x.Images)
             .WithOne(i => i.Product)
             .HasForeignKey(i => i.ProductId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(x => x.Sku).HasDatabaseName("idx_products_sku")
             .HasFilter("sku IS NOT NULL");
            e.HasIndex(x => new { x.ProductType, x.Region })
             .HasDatabaseName("idx_products_type_region");
            e.HasIndex(x => x.IsDeleted).HasDatabaseName("idx_products_is_deleted");

            e.HasMany(x => x.DollTokens)
             .WithOne(t => t.Doll)
             .HasForeignKey(t => t.DollId)
             .OnDelete(DeleteBehavior.Restrict);

            e.Ignore(x => x.CanMintTokens);

            // P03a — mỗi Product có đúng 1 model 3D (Character). model_id NULL = chưa gán.
            e.Property(x => x.ModelId).HasColumnName("model_id").IsRequired(false);
            e.HasOne(x => x.Model)
             .WithMany(c => c.ProductsAsModel)
             .HasForeignKey(x => x.ModelId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.ModelId).IsUnique()
             .HasDatabaseName("idx_products_model_id")
             .HasFilter("model_id IS NOT NULL");
        });

        // ── ProductImage (D10) ────────────────────────────────
        modelBuilder.Entity<ProductImage>(e =>
        {
            e.ToTable("product_images");
            e.HasKey(x => x.Id);
            // F-025: Id do domain tự sinh (Guid.CreateVersion7) → EF KHÔNG coi
            // "Id đã có giá trị" là bản ghi cũ (sinh UPDATE thay vì INSERT).
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(x => x.ProductId).HasColumnName("product_id");
            e.Property(x => x.Url).HasColumnName("url").IsRequired();
            e.Property(x => x.AltEn).HasColumnName("alt_en").HasMaxLength(ProductImage.MaxAltLength).IsRequired();
            e.Property(x => x.AltVi).HasColumnName("alt_vi").HasMaxLength(ProductImage.MaxAltLength).IsRequired();
            e.Property(x => x.CaptionEn).HasColumnName("caption_en").HasMaxLength(ProductImage.MaxCaptionLength).IsRequired(false);
            e.Property(x => x.CaptionVi).HasColumnName("caption_vi").HasMaxLength(ProductImage.MaxCaptionLength).IsRequired(false);
            e.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => new { x.ProductId, x.SortOrder }).HasDatabaseName("idx_product_images_product_sort");
        });

        // ── Region ───────────────────────────────────────────
        modelBuilder.Entity<Region>(e =>
        {
            e.ToTable("regions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("name").IsRequired();
            e.Property(x => x.Slug).HasColumnName("slug").IsRequired();
            e.Property(x => x.Description).HasColumnName("description").IsRequired(false);
            e.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
            e.Property(x => x.ProvinceCode).HasColumnName("province_code").IsRequired(false).HasMaxLength(5);
            e.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            e.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("idx_regions_slug");
            e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("idx_regions_name");
            e.HasIndex(x => x.IsActive).HasDatabaseName("idx_regions_is_active");

            // One Region has many Checkpoints, Characters, Products (all nullable FKs)
            e.HasMany(x => x.Checkpoints)
             .WithOne(c => c.RegionEntity)
             .HasForeignKey(c => c.RegionId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.SetNull);

            e.HasMany(x => x.Characters)
             .WithOne(c => c.RegionEntity)
             .HasForeignKey(c => c.RegionId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.SetNull);

            e.HasMany(x => x.Products)
             .WithOne(p => p.RegionEntity)
             .HasForeignKey(p => p.RegionId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // ── Character ─────────────────────────────────────────
        modelBuilder.Entity<Character>(e =>
        {
            e.ToTable("characters");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.Region).HasColumnName("region");
            e.Property(x => x.RegionId).HasColumnName("region_id").IsRequired(false);
            e.Property(x => x.ModelUrl).HasColumnName("model_url");
            e.Property(x => x.AnimationClips).HasColumnName("animation_clips").HasColumnType("jsonb");
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted").HasDefaultValue(false);
            // V07 — thông tin file model (R2) + tham số hiển thị
            e.Property(x => x.ModelKey).HasColumnName("model_key").IsRequired(false);
            e.Property(x => x.ModelSizeBytes).HasColumnName("model_size_bytes").IsRequired(false);
            e.Property(x => x.ModelUploadedAt).HasColumnName("model_uploaded_at").IsRequired(false);
            e.Property(x => x.ModelScale).HasColumnName("model_scale").HasDefaultValue(2.0);
            e.Property(x => x.ModelPositionY).HasColumnName("model_position_y").HasDefaultValue(-1.2);
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
            // Origin V-XXX fix-admin-baseline: FK ngược tới Product (migration AddCharacterProductId).
            e.Property(x => x.ProductId).HasColumnName("product_id");
            e.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.SetNull);
            e.Ignore(x => x.HasFile);
        });

        // ── StoryChapter ──────────────────────────────────────
        modelBuilder.Entity<StoryChapter>(e =>
        {
            e.ToTable("story_chapters");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Title).HasColumnName("title");
            e.Property(x => x.TitleVi).HasColumnName("title_vi").IsRequired(false);
            e.Property(x => x.ContentKey).HasColumnName("content_key");
            e.Property(x => x.Region).HasColumnName("region");
            e.Property(x => x.UnlockCondition).HasColumnName("unlock_condition").HasColumnType("jsonb");
            e.Property(x => x.SortOrder).HasColumnName("sort_order");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        // ── Checkpoint ────────────────────────────────────────
        modelBuilder.Entity<Checkpoint>(e =>
        {
            e.ToTable("checkpoints");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.NameVi).HasColumnName("name_vi").IsRequired(false);
            e.Property(x => x.Latitude).HasColumnName("latitude").HasColumnType("decimal(10,7)");
            e.Property(x => x.Longitude).HasColumnName("longitude").HasColumnType("decimal(10,7)");
            e.Property(x => x.Radius).HasColumnName("radius");
            e.Property(x => x.StoryChapterId).HasColumnName("story_chapter_id");
            e.Property(x => x.RegionId).HasColumnName("region_id").IsRequired(false);
            e.Property(x => x.Region).HasColumnName("region");
            e.Property(x => x.StoryAssetUrl).HasColumnName("story_asset_url").IsRequired(false);
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            // V3-10
            e.Property(x => x.PlaceType).HasColumnName("place_type").HasMaxLength(16)
                .HasConversion(v => v.ToDb(), v => PlaceTypeExtensions.FromDb(v));
            e.Property(x => x.SummaryEn).HasColumnName("summary_en").IsRequired(false);
            e.Property(x => x.SummaryVi).HasColumnName("summary_vi").IsRequired(false);
            e.Property(x => x.StoryEn).HasColumnName("story_en").IsRequired(false);
            e.Property(x => x.StoryVi).HasColumnName("story_vi").IsRequired(false);
            e.Property(x => x.Sources).HasColumnName("sources").IsRequired(false);
            e.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
            e.Property(x => x.IsPublished).HasColumnName("is_published").HasDefaultValue(false);
            e.Property(x => x.Slug).HasColumnName("slug");
            e.HasIndex(x => x.Slug).IsUnique().HasFilter("slug IS NOT NULL").HasDatabaseName("ux_checkpoints_slug");
            e.Ignore(x => x.ProvinceCode); // computed từ RegionEntity.ProvinceCode

            e.HasOne(x => x.StoryChapter).WithMany(c => c.Checkpoints).HasForeignKey(x => x.StoryChapterId)
             .IsRequired(false).OnDelete(DeleteBehavior.SetNull);
            e.HasMany(x => x.Images).WithOne().HasForeignKey(i => i.CheckpointId).OnDelete(DeleteBehavior.Cascade);
        });

        // ── CheckpointImage (V3-10) ───────────────────────────────────────────
        modelBuilder.Entity<CheckpointImage>(e =>
        {
            e.ToTable("checkpoint_images");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever(); // F-025: Id tạo ở domain, thêm qua navigation phải là INSERT
            e.Property(x => x.CheckpointId).HasColumnName("checkpoint_id");
            e.Property(x => x.R2Key).HasColumnName("r2_key").IsRequired();
            e.Property(x => x.ThumbR2Key).HasColumnName("thumb_r2_key").IsRequired(false);
            e.Property(x => x.Width).HasColumnName("width");
            e.Property(x => x.Height).HasColumnName("height");
            e.Property(x => x.AltEn).HasColumnName("alt_en").IsRequired(false);
            e.Property(x => x.AltVi).HasColumnName("alt_vi").IsRequired(false);
            e.Property(x => x.Credit).HasColumnName("credit").IsRequired();
            e.Property(x => x.License).HasColumnName("license").IsRequired();
            e.Property(x => x.SourceUrl).HasColumnName("source_url").IsRequired(false);
            e.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => x.CheckpointId).HasDatabaseName("idx_checkpoint_images_cp");
        });

        // ── CheckinRecord ─────────────────────────────────────
        modelBuilder.Entity<CheckinRecord>(e =>
        {
            e.ToTable("checkin_records");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TravelerId).HasColumnName("traveler_id");
            e.Property(x => x.CheckpointId).HasColumnName("checkpoint_id");
            e.Property(x => x.CheckinAt).HasColumnName("checkin_at");
            e.Property(x => x.ClientGeneratedId).HasColumnName("client_generated_id");
            e.Property(x => x.SyncStatus).HasColumnName("sync_status")
             .HasConversion(v => v.ToString(), v => Enum.Parse<SyncStatus>(v));
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            // GPS fields
            e.Property(x => x.Latitude).HasColumnName("latitude").HasColumnType("decimal(10,7)").HasDefaultValue(0.0);
            e.Property(x => x.Longitude).HasColumnName("longitude").HasColumnType("decimal(10,7)").HasDefaultValue(0.0);
            e.Property(x => x.Accuracy).HasColumnName("accuracy").IsRequired(false);

            // Gamification fields
            e.Property(x => x.DollTokenId).HasColumnName("doll_token_id").IsRequired(false);
            e.Property(x => x.XpAwarded).HasColumnName("xp_awarded").HasDefaultValue(0);

            e.Ignore(x => x.IsTokenCheckin); // computed property — not persisted

            e.HasIndex(["TravelerId", "CheckinAt"]).HasDatabaseName("idx_checkin_records_traveler_checkin");
            e.HasIndex(["TravelerId", "CheckpointId", "ClientGeneratedId"]).IsUnique()
             .HasDatabaseName("idx_checkin_records_idempotency");

            e.HasOne(x => x.Traveler).WithMany().HasForeignKey(x => x.TravelerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Checkpoint).WithMany().HasForeignKey(x => x.CheckpointId).OnDelete(DeleteBehavior.Cascade);

            // Tight FK to DollToken — nullable so set-null on delete preserves CheckinRecord.
            e.HasOne(x => x.DollToken)
             .WithMany(t => t.CheckinRecords)
             .HasForeignKey(x => x.DollTokenId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // ── Stamp ─────────────────────────────────────────────
        modelBuilder.Entity<Stamp>(e =>
        {
            e.ToTable("stamps");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TravelerId).HasColumnName("traveler_id");
            e.Property(x => x.CheckpointId).HasColumnName("checkpoint_id");
            e.Property(x => x.ImageUrl).HasColumnName("image_url");
            e.Property(x => x.EarnedAt).HasColumnName("earned_at");

            e.HasIndex(["TravelerId", "CheckpointId"]).IsUnique().HasDatabaseName("idx_stamps_traveler_checkpoint");
            e.HasIndex(x => x.TravelerId).HasDatabaseName("idx_stamps_traveler_id");
            e.HasOne(x => x.Checkpoint).WithMany().HasForeignKey(x => x.CheckpointId).OnDelete(DeleteBehavior.Cascade);
        });

        // ── Badge ─────────────────────────────────────────────
        modelBuilder.Entity<Badge>(e =>
        {
            e.ToTable("badges");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.ImageUrl).HasColumnName("image_url");
            e.Property(x => x.ConditionType).HasColumnName("condition_type")
             .HasConversion(v => v.ToString(), v => Enum.Parse<ConditionType>(v));
            e.Property(x => x.ConditionValue).HasColumnName("condition_value").HasColumnType("jsonb");
        });


        // ── Partner ───────────────────────────────────────────
        modelBuilder.Entity<Partner>(e =>
        {
            e.ToTable("partners");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.Type).HasColumnName("type")
             .HasConversion(v => v.ToString(), v => Enum.Parse<PartnerType>(v));
            e.Property(x => x.ContactEmail).HasColumnName("contact_email");
            e.Property(x => x.PhoneNumber).HasColumnName("phone_number");
            e.Property(x => x.Address).HasColumnName("address");
            e.Property(x => x.Latitude).HasColumnName("latitude").HasColumnType("decimal(10,7)");
            e.Property(x => x.Longitude).HasColumnName("longitude").HasColumnType("decimal(10,7)");
            e.Property(x => x.PriorityScore).HasColumnName("priority_score");
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            e.HasIndex(x => x.PriorityScore).HasDatabaseName("idx_partners_priority_score");
            e.HasMany(x => x.Vouchers).WithOne(v => v.Partner).HasForeignKey(v => v.PartnerId).OnDelete(DeleteBehavior.Cascade);
        });

        // ── Voucher ───────────────────────────────────────────
        modelBuilder.Entity<Voucher>(e =>
        {
            e.ToTable("vouchers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PartnerId).HasColumnName("partner_id");
            e.Property(x => x.Title).HasColumnName("title");
            e.Property(x => x.TitleVi).HasColumnName("title_vi").IsRequired(false);
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.DescriptionVi).HasColumnName("description_vi").IsRequired(false);
            e.Property(x => x.DiscountType).HasColumnName("discount_type")
             .HasConversion(v => v.ToString(), v => Enum.Parse<DiscountType>(v));
            e.Property(x => x.DiscountValue).HasColumnName("discount_value").HasColumnType("decimal(10,2)");
            e.Property(x => x.MinimumSpend).HasColumnName("minimum_spend").HasColumnType("decimal(10,2)");
            e.Property(x => x.MaxRedemptions).HasColumnName("max_redemptions");
            e.Property(x => x.ValidFrom).HasColumnName("valid_from");
            e.Property(x => x.ValidUntil).HasColumnName("valid_until");
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            e.HasIndex(x => x.PartnerId).HasDatabaseName("idx_vouchers_partner_id");
        });

        // ── ChatDailyUsage (V3-08) — traveler_id = Guid.Empty là hàng tổng hệ thống ⇒ không FK ──
        modelBuilder.Entity<ChatDailyUsage>(e =>
        {
            e.ToTable("chat_daily_usage");
            e.HasKey(x => new { x.TravelerId, x.Day });
            e.Property(x => x.TravelerId).HasColumnName("traveler_id");
            e.Property(x => x.Day).HasColumnName("day");
            e.Property(x => x.Questions).HasColumnName("questions").HasDefaultValue(0);
            e.Property(x => x.Tokens).HasColumnName("tokens").HasDefaultValue(0);
            e.Property(x => x.TtsChars).HasColumnName("tts_chars").HasDefaultValue(0);
        });

        // ── PaymentOrder / PaymentEvent (V4-14 — docs/v4/10-THANH-TOAN-PREMIUM.md mục 4) ──
        modelBuilder.Entity<PaymentOrder>(e =>
        {
            e.ToTable("payment_orders");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(16).IsRequired();
            e.Property(x => x.TravelerId).HasColumnName("traveler_id").IsRequired();
            e.Property(x => x.AccountId).HasColumnName("account_id").IsRequired();
            e.Property(x => x.Provider).HasColumnName("provider").HasMaxLength(16).IsRequired();
            e.Property(x => x.Product).HasColumnName("product").HasMaxLength(32).IsRequired();
            e.Property(x => x.Currency).HasColumnName("currency").HasColumnType("char(3)").IsRequired();
            e.Property(x => x.AmountMinor).HasColumnName("amount_minor").IsRequired();
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(20).IsRequired();
            e.Property(x => x.ProviderOrderId).HasColumnName("provider_order_id").HasMaxLength(64);
            e.Property(x => x.ProviderPaymentId).HasColumnName("provider_payment_id").HasMaxLength(64);
            e.Property(x => x.PaidAmountMinor).HasColumnName("paid_amount_minor");
            e.Property(x => x.Language).HasColumnName("language").HasColumnType("char(2)").IsRequired();
            e.Property(x => x.ConsentAt).HasColumnName("consent_at").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at").IsRequired();
            e.Property(x => x.PaidAt).HasColumnName("paid_at");
            e.Property(x => x.SeenAt).HasColumnName("seen_at");
            e.Property(x => x.RefundedAt).HasColumnName("refunded_at");
            e.Property(x => x.SubscriptionId).HasColumnName("subscription_id");
            e.Property(x => x.ManagerNote).HasColumnName("manager_note").HasMaxLength(500);
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => x.ProviderOrderId).IsUnique();
            e.HasIndex(x => x.ProviderPaymentId).IsUnique();
            e.HasIndex(x => new { x.TravelerId, x.CreatedAt }).IsDescending(false, true);
            e.HasIndex(x => new { x.Status, x.CreatedAt }).IsDescending(false, true);
            e.HasOne<Traveler>().WithMany().HasForeignKey(x => x.TravelerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PassportAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PremiumSubscription>().WithMany().HasForeignKey(x => x.SubscriptionId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PaymentEvent>(e =>
        {
            e.ToTable("payment_events");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(x => x.Provider).HasColumnName("provider").HasMaxLength(16).IsRequired();
            e.Property(x => x.ProviderEventId).HasColumnName("provider_event_id").HasMaxLength(80).IsRequired();
            e.Property(x => x.EventType).HasColumnName("event_type").HasMaxLength(60).IsRequired();
            e.Property(x => x.OrderId).HasColumnName("order_id");
            e.Property(x => x.Outcome).HasColumnName("outcome").HasMaxLength(24);
            e.Property(x => x.AmountMinor).HasColumnName("amount_minor");
            e.Property(x => x.Currency).HasColumnName("currency").HasColumnType("char(3)");
            e.Property(x => x.Payload).HasColumnName("payload").HasColumnType("jsonb").IsRequired();
            e.Property(x => x.ReceivedAt).HasColumnName("received_at").IsRequired();
            e.HasIndex(x => new { x.Provider, x.ProviderEventId }).IsUnique();
            e.HasOne<PaymentOrder>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        });

        // ── EmailSendLog (V4-13) — đếm thư khách tự kích theo địa chỉ nhận (SHA-256) ──
        modelBuilder.Entity<EmailSendLog>(e =>
        {
            e.ToTable("email_send_log");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").UseSerialColumn(); // bigserial
            e.Property(x => x.RecipientHash).HasColumnName("recipient_hash").HasMaxLength(64).IsRequired();
            e.Property(x => x.SentAt).HasColumnName("sent_at").IsRequired();
            e.HasIndex(x => new { x.RecipientHash, x.SentAt });
        });

        // ── GuestChatUsage ──────────────────────────────────────────
        modelBuilder.Entity<GuestChatUsage>(e =>
        {
            e.ToTable("guest_chat_usages");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.IpHash).HasColumnName("ip_hash").IsRequired();
            e.Property(x => x.Count).HasColumnName("count").HasDefaultValue(0);
            e.Property(x => x.FirstAt).HasColumnName("first_at");
            e.Property(x => x.LastAt).HasColumnName("last_at");

            e.HasIndex(x => x.IpHash).IsUnique().HasDatabaseName("idx_guest_chat_usages_ip_hash");
            e.HasIndex(x => x.LastAt).HasDatabaseName("idx_guest_chat_usages_last_at");
        });

        // ── TravelerVoucher ───────────────────────────────────
        modelBuilder.Entity<TravelerVoucher>(e =>
        {
            e.ToTable("traveler_vouchers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TravelerId).HasColumnName("traveler_id");
            e.Property(x => x.VoucherId).HasColumnName("voucher_id");
            e.Property(x => x.ClaimedAt).HasColumnName("claimed_at");
            e.Property(x => x.RedeemedAt).HasColumnName("redeemed_at");
            e.Property(x => x.RedemptionCode).HasColumnName("redemption_code");

            e.HasIndex(x => x.RedemptionCode).IsUnique().HasDatabaseName("idx_traveler_vouchers_redemption_code");
            e.HasIndex(x => x.TravelerId).HasDatabaseName("idx_traveler_vouchers_traveler_id");
            e.HasOne(x => x.Voucher).WithMany().HasForeignKey(x => x.VoucherId).OnDelete(DeleteBehavior.Cascade);
        });

        // ── ChatSession ───────────────────────────────────────
        modelBuilder.Entity<ChatSession>(e =>
        {
            e.ToTable("chat_sessions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TravelerId).HasColumnName("traveler_id");
            e.Property(x => x.StartedAt).HasColumnName("started_at");
            e.Property(x => x.LastMessageAt).HasColumnName("last_message_at");
            e.Property(x => x.TurnCount).HasColumnName("turn_count");
            e.Property(x => x.CondensedContext).HasColumnName("condensed_context");
            e.Property(x => x.CurrentCheckpointId).HasColumnName("current_checkpoint_id");

            e.HasIndex(x => x.TravelerId).HasDatabaseName("idx_chat_sessions_traveler_id");
            e.HasOne<Traveler>().WithMany().HasForeignKey(x => x.TravelerId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Messages).WithOne().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Cascade);
        });

        // ── ChatMessage ───────────────────────────────────────
        modelBuilder.Entity<ChatMessage>(e =>
        {
            e.ToTable("chat_messages");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SessionId).HasColumnName("session_id");
            e.Property(x => x.Role).HasColumnName("role")
             .HasConversion(v => v.ToString(), v => Enum.Parse<MessageRole>(v));
            e.Property(x => x.Content).HasColumnName("content");
            e.Property(x => x.AudioUrl).HasColumnName("audio_url");
            e.Property(x => x.ActionTags).HasColumnName("action_tags").HasColumnType("text[]");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            e.HasIndex(x => new { x.SessionId, x.CreatedAt }).HasDatabaseName("idx_chat_messages_session_created");
        });

        // ── Translation ───────────────────────────────────────
        modelBuilder.Entity<Translation>(e =>
        {
            e.ToTable("translations");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.LanguageCode).HasColumnName("language_code");
            e.Property(x => x.ContentKey).HasColumnName("content_key");
            e.Property(x => x.ContentValue).HasColumnName("content_value");

            e.HasIndex(["LanguageCode", "ContentKey"]).IsUnique().HasDatabaseName("idx_translations_lookup");
        });

        // ── DollToken ──────────────────────────────────────────
        // Token format: "VID-XXXXX-XXXXX-XXXXX-XXXXX-XXXXX-XXXXX" (up to 64 chars).
        // Stores the actual QR code printed on the physical doll packaging.
        modelBuilder.Entity<DollToken>(e =>
        {
            e.ToTable("doll_tokens");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Token).HasColumnName("token").IsRequired();
            e.Property(x => x.DollId).HasColumnName("doll_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.GeneratedAt).HasColumnName("generated_at");
            e.Property(x => x.ClaimedAt).HasColumnName("claimed_at");
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            e.Property(x => x.IsUsed).HasColumnName("is_used").HasDefaultValue(false);
            e.Property(x => x.UsedAt).HasColumnName("used_at");
            // V07 — thu hồi + nguồn gốc lô mã
            e.Property(x => x.RevokedAt).HasColumnName("revoked_at").IsRequired(false);
            e.Property(x => x.RevokeReason).HasColumnName("revoke_reason").IsRequired(false);
            e.Property(x => x.BatchLabel).HasColumnName("batch_label").IsRequired(false);
            // V27 — lô chính, ghi chú, lịch sử in/xuất
            e.Property(x => x.BatchId).HasColumnName("batch_id").IsRequired(false);
            e.Property(x => x.Note).HasColumnName("note").IsRequired(false).HasMaxLength(500);
            e.Property(x => x.PrintedAt).HasColumnName("printed_at").IsRequired(false);
            e.Property(x => x.ExportedAt).HasColumnName("exported_at").IsRequired(false);
            e.Property(x => x.CreatedByStaffId).HasColumnName("created_by_staff_id").IsRequired(false);
            e.Property(x => x.RowVersion).HasColumnName("row_version").IsConcurrencyToken().ValueGeneratedNever();

            e.HasIndex(x => x.Token).IsUnique().HasDatabaseName("idx_doll_tokens_token");
            e.HasIndex(x => x.DollId).HasDatabaseName("idx_doll_tokens_doll_id");
            e.HasIndex(x => x.UserId).HasDatabaseName("idx_doll_tokens_user_id");
            e.HasIndex(x => new { x.DollId, x.BatchLabel }).HasDatabaseName("idx_doll_tokens_batch_label");
            e.HasIndex(x => x.BatchId).HasDatabaseName("idx_doll_tokens_batch_id");
        });

        // ── DollTokenBatch ──────────────────────────────────────
        modelBuilder.Entity<DollTokenBatch>(e =>
        {
            e.ToTable("doll_token_batches");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DollId).HasColumnName("doll_id");
            e.Property(x => x.Label).HasColumnName("label").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.CreatedByStaffId).HasColumnName("created_by_staff_id").IsRequired(false);
            e.Property(x => x.TotalCount).HasColumnName("total_count").HasDefaultValue(0);
            e.Property(x => x.Note).HasColumnName("note").IsRequired(false).HasMaxLength(500);
            e.Property(x => x.ArchivedAt).HasColumnName("archived_at").IsRequired(false);

            e.HasIndex(x => new { x.DollId, x.Label }).IsUnique().HasDatabaseName("idx_doll_token_batches_doll_label");
            e.HasIndex(x => x.CreatedAt).HasDatabaseName("idx_doll_token_batches_created_at");
        });

        // ── DollTokenEvent ──────────────────────────────────────
        modelBuilder.Entity<DollTokenEvent>(e =>
        {
            e.ToTable("doll_token_events");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TokenId).HasColumnName("token_id");
            e.Property(x => x.Kind).HasColumnName("kind").IsRequired();
            e.Property(x => x.ActorStaffId).HasColumnName("actor_staff_id").IsRequired(false);
            e.Property(x => x.ActorTravelerId).HasColumnName("actor_traveler_id").IsRequired(false);
            e.Property(x => x.Note).HasColumnName("note").IsRequired(false).HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            // V3-01: FK đã có trong DB (migration V27) — khai báo để EF chèn token trước event cùng một SaveChanges.
            e.HasOne<DollToken>().WithMany().HasForeignKey(x => x.TokenId)
                .HasConstraintName("fk_doll_token_events_token").OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.TokenId).HasDatabaseName("idx_doll_token_events_token_id");
            e.HasIndex(x => x.CreatedAt).HasDatabaseName("idx_doll_token_events_created_at");
            e.HasIndex(x => new { x.TokenId, x.CreatedAt }).HasDatabaseName("idx_doll_token_events_token_time");
        });

        // ── QrImportPreview (V3-01) ─────────────────────────────
        modelBuilder.Entity<QrImportPreview>(e =>
        {
            e.ToTable("qr_import_previews");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.StaffId).HasColumnName("staff_id");
            e.Property(x => x.ProductId).HasColumnName("product_id");
            e.Property(x => x.Payload).HasColumnName("payload").HasColumnType("jsonb").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            e.Property(x => x.CommittedAt).HasColumnName("committed_at").IsRequired(false);

            e.HasIndex(x => x.ExpiresAt).HasDatabaseName("idx_qr_import_previews_expires_at");
        });

        // ── ClaimFailure ────────────────────────────────────────
        modelBuilder.Entity<ClaimFailure>(e =>
        {
            e.ToTable("claim_failures");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.IpHash).HasColumnName("ip_hash").IsRequired();
            e.Property(x => x.ReasonCode).HasColumnName("reason_code").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            e.HasIndex(x => x.IpHash).HasDatabaseName("idx_claim_failures_ip_hash");
            e.HasIndex(x => x.CreatedAt).HasDatabaseName("idx_claim_failures_created_at");
            e.HasIndex(x => new { x.IpHash, x.CreatedAt }).HasDatabaseName("idx_claim_failures_ip_time");
        });

        // ── XpTransaction ─────────────────────────────────────
        modelBuilder.Entity<XpTransaction>(e =>
        {
            e.ToTable("xp_transactions");
            e.HasKey(x => x.Id);
            // F-025: Id do domain tự sinh (Guid.NewGuid) → EF KHÔNG được coi
            // "Id đã có giá trị" là bản ghi cũ khi con mới được thêm qua navigation.
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.Amount).HasColumnName("amount");
            e.Property(x => x.Source).HasColumnName("source")
             .HasConversion(v => v.ToString(), v => Enum.Parse<XpSource>(v));
            e.Property(x => x.Timestamp).HasColumnName("timestamp");

            e.HasIndex(x => x.UserId).HasDatabaseName("idx_xp_transactions_user_id");
        });

        // CollectionItem table removed — data migrated to products table.

        // ── UserGamificationProfile ────────────────────────────
        modelBuilder.Entity<UserGamificationProfile>(e =>
        {
            e.ToTable("user_gamification_profiles");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.TotalXp).HasColumnName("total_xp").HasDefaultValue(0);
            e.Property(x => x.CurrentLevel).HasColumnName("current_level").HasDefaultValue(0);
            e.Property(x => x.CheckinsCount).HasColumnName("checkins_count").HasDefaultValue(0);
            e.Property(x => x.StampsUnlocked).HasColumnName("stamps_unlocked").HasDefaultValue(0);
            e.Property(x => x.BadgesEarned).HasColumnName("badges_earned").HasDefaultValue(0);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.LastUpdatedAt).HasColumnName("last_updated_at");
            e.Property(x => x.RowVersion).HasColumnName("row_version").IsConcurrencyToken().ValueGeneratedNever();

            e.HasIndex(x => x.UserId).IsUnique()
             .HasDatabaseName("idx_user_gamification_profiles_user_id");

            // F-026: cột user_id của các bảng con chứa TRAVELER id (= profile.UserId),
            // không phải profile.Id. FK trỏ vào khoá thay thế user_gamification_profiles.user_id
            // để mọi truy vấn "WHERE user_id = travelerId" đúng nghĩa.

            // Two-way nav: Stamps ↔ Profile (cascade delete of profile purges stamps).
            e.HasMany(x => x.Stamps)
             .WithOne(s => s.Profile)
             .HasForeignKey(s => s.UserId)
             .HasPrincipalKey(p => p.UserId)
             .OnDelete(DeleteBehavior.Cascade);

            // Two-way nav: Badges ↔ Profile (cascade delete of profile purges badges).
            e.HasMany(x => x.Badges)
             .WithOne(b => b.Profile)
             .HasForeignKey(b => b.UserId)
             .HasPrincipalKey(p => p.UserId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasMany(x => x.XpTransactions)
             .WithOne()
             .HasForeignKey(t => t.UserId)
             .HasPrincipalKey(p => p.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── UserStamp ──────────────────────────────────────────
        // Navigations: Profile (FK to UserGamificationProfile, cascade) +
        //              Checkpoint (FK to Checkpoint, restrict — do not cascade-delete
        //              a checkpoint just because a user earned a stamp there).
        modelBuilder.Entity<UserStamp>(e =>
        {
            e.ToTable("user_stamps");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever(); // F-025
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.CheckpointId).HasColumnName("checkpoint_id");
            e.Property(x => x.UnlockedAt).HasColumnName("unlocked_at");
            e.Property(x => x.HasDollBonus).HasColumnName("has_doll_bonus").HasDefaultValue(false);

            e.HasIndex(x => new { x.UserId, x.CheckpointId }).IsUnique()
             .HasDatabaseName("idx_user_stamps_user_checkpoint");
            e.HasIndex(x => x.UserId).HasDatabaseName("idx_user_stamps_user_id");

            // Profile FK is already declared on the principal side (UserGamificationProfile.Stamps).
            // Here we explicitly declare Checkpoint FK so EF treats it as a real FK instead
            // of a dangling Guid.
            e.HasOne(x => x.Checkpoint)
             .WithMany()
             .HasForeignKey(x => x.CheckpointId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── UserBadge ──────────────────────────────────────────
        // Navigations: Profile (FK to UserGamificationProfile, cascade) +
        //              Badge (FK to Badge, cascade — when a Badge is deleted, all
        //              earned entries go with it).
        modelBuilder.Entity<UserBadge>(e =>
        {
            e.ToTable("user_badges");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever(); // F-025
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BadgeId).HasColumnName("badge_id");
            e.Property(x => x.EarnedAt).HasColumnName("earned_at");

            e.HasIndex(x => new { x.UserId, x.BadgeId }).IsUnique()
             .HasDatabaseName("idx_user_badges_user_badge");
            e.HasIndex(x => x.UserId).HasDatabaseName("idx_user_badges_user_id");

            // Badge FK: explicitly declared so EF treats it as a real FK instead
            // of a dangling Guid.
            e.HasOne(x => x.Badge)
             .WithMany(b => b.UserBadges)
             .HasForeignKey(x => x.BadgeId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── HanoiKnowledge ──────────────────────────────────────
        modelBuilder.Entity<HanoiKnowledge>(e =>
        {
            e.ToTable("hanoi_knowledge");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Category).HasColumnName("category").IsRequired();
            e.Property(x => x.Topic).HasColumnName("topic").IsRequired();
            e.Property(x => x.Question).HasColumnName("question").IsRequired();
            e.Property(x => x.Answer).HasColumnName("answer").IsRequired();
            e.Property(x => x.Keywords).HasColumnName("keywords");
            e.Property(x => x.Language).HasColumnName("language").IsRequired();
            e.Property(x => x.Source).HasColumnName("source");
            e.Property(x => x.Aliases).HasColumnName("aliases");
            e.Property(x => x.Latitude).HasColumnName("latitude");
            e.Property(x => x.Longitude).HasColumnName("longitude");
            e.Property(x => x.OpeningHours).HasColumnName("opening_hours");
            e.Property(x => x.Dishes).HasColumnName("dishes");
            e.Property(x => x.StartsOn).HasColumnName("starts_on");
            e.Property(x => x.EndsOn).HasColumnName("ends_on");
            e.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            e.HasIndex(x => x.Language).HasDatabaseName("idx_hanoi_knowledge_lang")
                .HasFilter("is_active = true");
            e.HasIndex(x => x.Category).HasDatabaseName("idx_hanoi_knowledge_category")
                .HasFilter("is_active = true");
        });

        // ── FoodPlace (danh bạ quán OSM) ────────────────────────
        modelBuilder.Entity<FoodPlace>(e =>
        {
            e.ToTable("food_places");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("name").IsRequired();
            e.Property(x => x.Address).HasColumnName("address").IsRequired();
            e.Property(x => x.Latitude).HasColumnName("latitude");
            e.Property(x => x.Longitude).HasColumnName("longitude");
            e.Property(x => x.Kind).HasColumnName("kind").IsRequired();
            e.Property(x => x.Dishes).HasColumnName("dishes");
            e.Property(x => x.OpeningHours).HasColumnName("opening_hours");
            e.Property(x => x.Source).HasColumnName("source").IsRequired();
            e.Property(x => x.SourceRef).HasColumnName("source_ref").IsRequired();
            e.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            e.HasIndex(x => x.SourceRef).IsUnique().HasDatabaseName("ux_food_places_source_ref");
        });

        // ── RefreshToken ────────────────────────────────────────
        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.ToTable("refresh_tokens");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TravelerId).HasColumnName("traveler_id").IsRequired();
            e.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at").IsRequired();
            e.Property(x => x.RevokedAt).HasColumnName("revoked_at");
            e.Property(x => x.ReplacedByTokenId).HasColumnName("replaced_by_token_id");
            e.Property(x => x.CreatedByIp).HasColumnName("created_by_ip");

            // Thuộc tính tính toán — không map xuống cột
            e.Ignore(x => x.IsRevoked);
            e.Ignore(x => x.IsExpired);
            e.Ignore(x => x.IsActive);

            e.HasIndex(x => x.TokenHash).IsUnique()
             .HasDatabaseName("idx_refresh_tokens_token_hash");
            e.HasIndex(x => x.TravelerId)
             .HasDatabaseName("idx_refresh_tokens_traveler_id");
            e.HasIndex(x => x.ExpiresAt)
             .HasDatabaseName("idx_refresh_tokens_expires_at");

            e.HasOne<Traveler>()
             .WithMany()
             .HasForeignKey(x => x.TravelerId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── AppErrorLog (V01) ────────────────────────────────────────
        // Nhật ký lỗi server (5xx) + client gửi về POST /api/v1/client-logs.
        // Giữ 30 ngày — MaintenanceCleanupService dọn.
        modelBuilder.Entity<AppErrorLog>(e =>
        {
            e.ToTable("app_error_logs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(x => x.TraceId).HasColumnName("trace_id").IsRequired();
            e.Property(x => x.Source).HasColumnName("source").IsRequired();
            e.Property(x => x.Level).HasColumnName("level").IsRequired();
            e.Property(x => x.Method).HasColumnName("method");
            e.Property(x => x.Path).HasColumnName("path");
            e.Property(x => x.StatusCode).HasColumnName("status_code");
            e.Property(x => x.ErrorCode).HasColumnName("error_code");
            e.Property(x => x.ExceptionType).HasColumnName("exception_type");
            e.Property(x => x.Message).HasColumnName("message").IsRequired();
            e.Property(x => x.Stack).HasColumnName("stack");
            e.Property(x => x.Actor).HasColumnName("actor");
            e.Property(x => x.UserAgent).HasColumnName("user_agent");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            e.HasIndex(x => x.TraceId).HasDatabaseName("idx_app_error_logs_trace_id");
            e.HasIndex(x => x.CreatedAt).IsDescending()
             .HasDatabaseName("idx_app_error_logs_created_at");
        });

        // ── ChatQuotaUsage (freemium — Dương; bảng tạo ở migration AddChatQuotaAndSubscription) ──
        modelBuilder.Entity<ChatQuotaUsage>(e =>
        {
            e.ToTable("chat_quota_usage");
            e.HasKey(x => x.TravelerId);
            e.Property(x => x.TravelerId).HasColumnName("traveler_id").ValueGeneratedNever();
            e.Property(x => x.DailyCount).HasColumnName("daily_count").IsRequired();
            e.Property(x => x.TokensUsed).HasColumnName("tokens_used").HasDefaultValue(0);
            e.Property(x => x.WindowStartedAt).HasColumnName("window_started_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();
            e.HasOne<Traveler>().WithMany().HasForeignKey(x => x.TravelerId).OnDelete(DeleteBehavior.Cascade);
        });

        // ── PremiumSubscription (freemium — Dương) ──
        modelBuilder.Entity<PremiumSubscription>(e =>
        {
            e.ToTable("premium_subscriptions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(x => x.TravelerId).HasColumnName("traveler_id").IsRequired();
            e.Property(x => x.Plan).HasColumnName("plan")
             .HasConversion(v => v.ToString(), v => Enum.Parse<SubscriptionPlan>(v));
            e.Property(x => x.Status).HasColumnName("status")
             .HasConversion(v => v.ToString(), v => Enum.Parse<SubscriptionStatus>(v));
            e.Property(x => x.StartedAt).HasColumnName("started_at").IsRequired();
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at").IsRequired();
            e.Property(x => x.CancelledAt).HasColumnName("cancelled_at");
            e.Property(x => x.PaymentProviderTxnId).HasColumnName("payment_provider_txn_id");
            e.Property(x => x.CreatedByAdmin).HasColumnName("created_by_admin").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            e.HasOne<Traveler>().WithMany().HasForeignKey(x => x.TravelerId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.TravelerId).HasDatabaseName("idx_premium_subs_traveler");
            e.HasIndex(x => new { x.Status, x.ExpiresAt }).HasDatabaseName("idx_premium_subs_status_expires");
        });

        // ── ChatIpAccount (chống nhiều tài khoản miễn phí trên 1 IP) ──
        modelBuilder.Entity<ChatIpAccount>(e =>
        {
            e.ToTable("chat_ip_accounts");
            e.HasKey(x => new { x.IpHash, x.TravelerId });
            e.Property(x => x.IpHash).HasColumnName("ip_hash");
            e.Property(x => x.TravelerId).HasColumnName("traveler_id");
            e.Property(x => x.LastSeenAt).HasColumnName("last_seen_at");
            e.HasOne<Traveler>().WithMany().HasForeignKey(x => x.TravelerId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.IpHash, x.LastSeenAt }).HasDatabaseName("idx_chat_ip_accounts_ip_seen");
        });

        // V3-19: sự kiện hành vi ẩn danh (không IP, không PII).
        modelBuilder.Entity<AnalyticsEvent>(e =>
        {
            e.ToTable("analytics_events");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(32).IsRequired();
            e.Property(x => x.TravelerId).HasColumnName("traveler_id");
            e.Property(x => x.SessionId).HasColumnName("session_id").HasMaxLength(64).IsRequired();
            e.Property(x => x.Lang).HasColumnName("lang").HasMaxLength(5);
            e.Property(x => x.Country).HasColumnName("country").HasMaxLength(2);
            e.Property(x => x.Props).HasColumnName("props").HasColumnType("jsonb").HasDefaultValueSql("'{}'::jsonb").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => new { x.CreatedAt, x.Name }).HasDatabaseName("idx_analytics_events_created_name");
            e.Property(x => x.VisitorId).HasColumnName("visitor_id").HasMaxLength(64);
            e.HasIndex(x => new { x.Name, x.CreatedAt, x.VisitorId }).HasDatabaseName("idx_analytics_events_name_created_visitor");
            e.HasIndex(x => new { x.VisitorId, x.CreatedAt }).HasFilter("name = 'page_view'").HasDatabaseName("idx_analytics_events_pageview_visitor");
        });

        // ── V3-21: sức khoẻ hệ thống ──────────────────────────
        modelBuilder.Entity<HealthSnapshot>(e =>
        {
            e.ToTable("health_snapshots");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.Overall).HasColumnName("overall").HasMaxLength(8).IsRequired();
            e.Property(x => x.Items).HasColumnName("items").HasColumnType("jsonb").IsRequired();
            e.HasIndex(x => x.CreatedAt).HasDatabaseName("idx_health_snapshots_created");
        });

        modelBuilder.Entity<JobRun>(e =>
        {
            e.ToTable("job_runs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Job).HasColumnName("job").HasMaxLength(40).IsRequired();
            e.Property(x => x.StartedAt).HasColumnName("started_at");
            e.Property(x => x.FinishedAt).HasColumnName("finished_at");
            e.Property(x => x.Ok).HasColumnName("ok");
            e.Property(x => x.Detail).HasColumnName("detail").HasMaxLength(500);
            e.HasIndex(x => new { x.Job, x.StartedAt }).HasDatabaseName("idx_job_runs_job_started");
        });

        modelBuilder.Entity<HealthCounter>(e =>
        {
            e.ToTable("health_counters");
            e.HasKey(x => new { x.Day, x.Key });
            e.Property(x => x.Day).HasColumnName("day");
            e.Property(x => x.Key).HasColumnName("key").HasMaxLength(32);
            e.Property(x => x.Count).HasColumnName("count");
        });
    }

    // ── JSON list helpers (jsonb <-> IReadOnlyList<T>) ─────────────────────────
    private static readonly JsonSerializerOptions JsonListOptions = new(JsonSerializerDefaults.Web);

    private static ValueConverter<IReadOnlyList<T>, string> JsonListConverter<T>() =>
        new(
            v => JsonSerializer.Serialize(v, JsonListOptions),
            v => string.IsNullOrWhiteSpace(v)
                ? new List<T>()
                : JsonSerializer.Deserialize<List<T>>(v, JsonListOptions) ?? new List<T>());

    private static ValueComparer<IReadOnlyList<T>> JsonListComparer<T>() =>
        new(
            (a, b) => (a == null && b == null) || (a != null && b != null && a.SequenceEqual(b)),
            v => v.Aggregate(0, (h, x) => HashCode.Combine(h, x == null ? 0 : x.GetHashCode())),
            v => v.ToList());
}
