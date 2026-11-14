using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services;

/// <summary>Số dòng đã xoá / ẩn khi xoá vĩnh viễn 1 tài khoản (ghi vào audit, không có email).</summary>
public sealed record AccountErasureCounts(
    int ChatMessages, int ChatSessions, int Checkins, int UserStamps, int LegacyStamps,
    int Badges, int XpTransactions, int Profiles, int IpLinks, int Requests, int AnalyticsUnlinked)
{
    public override string ToString() =>
        $"chat {ChatSessions} sessions / {ChatMessages} messages, checkins {Checkins}, stamps {UserStamps}+{LegacyStamps}, " +
        $"badges {Badges}, xp {XpTransactions}, profiles {Profiles}, ip links {IpLinks}, requests anonymized {Requests}, analytics unlinked {AnalyticsUnlinked}";
}

/// <summary>
/// V4-27: xoá vĩnh viễn (anonymize) tài khoản ⇒ xoá dữ liệu của MỌI traveler liên kết + ẩn liên hệ trong phiếu yêu cầu,
/// cùng 1 transaction với <see cref="PassportAccount.Anonymize"/>. Bảng duyệt ở Bước 0 V4-27 (docs/v4/PROGRESS.md).
/// GIỮ: payment_orders / payment_events / premium_subscriptions (chứng từ tiền), doll_tokens / doll_token_events,
/// traveler_vouchers, chat_daily_usage / chat_quota_usage (bộ đếm), staff_audit_logs, dòng travelers (FK Restrict từ payment_orders);
/// analytics_events GIỮ lâu dài (chủ dự án 14/11) nhưng gỡ liên kết traveler_id ⇒ NULL;
/// app_error_logs, refresh_tokens tự xoá theo hạn ở MaintenanceCleanupService.
/// </summary>
public sealed class AccountDataEraser(ApplicationDbContext db)
{
    public const string RemovedName = "(đã xoá)";

    /// <summary>Gọi khi tài khoản đã xoá mềm và chưa anonymize; lưu luôn <paramref name="acc"/> đã ẩn danh.</summary>
    public async Task<AccountErasureCounts> EraseAsync(PassportAccount acc, DateTime nowUtc, CancellationToken ct)
    {
        var id = acc.Id;
        var oldEmail = acc.Email.Trim().ToLowerInvariant(); // lấy TRƯỚC khi Anonymize đổi email
        acc.Anonymize(nowUtc);
        var anonEmail = acc.Email;

        // Npgsql bật retry ⇒ transaction tự mở phải chạy trong execution strategy (như PaymentService).
        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            Task<int> Sql(FormattableString sql) => db.Database.ExecuteSqlInterpolatedAsync(sql, ct);

            // Con trước cha (tham số đặt tên chạy theo thứ tự viết): tin nhắn ⇒ phiên; tem / huy hiệu / XP ⇒ hồ sơ gamification ⇒ check-in.
            var counts = new AccountErasureCounts(
                ChatMessages: await Sql($"DELETE FROM chat_messages WHERE session_id IN (SELECT s.id FROM chat_sessions s JOIN travelers t ON t.id = s.traveler_id WHERE t.linked_account_id = {id})"),
                ChatSessions: await Sql($"DELETE FROM chat_sessions WHERE traveler_id IN (SELECT id FROM travelers WHERE linked_account_id = {id})"),
                UserStamps: await Sql($"DELETE FROM user_stamps WHERE user_id IN (SELECT id FROM travelers WHERE linked_account_id = {id})"),
                LegacyStamps: await Sql($"DELETE FROM stamps WHERE traveler_id IN (SELECT id FROM travelers WHERE linked_account_id = {id})"),
                Badges: await Sql($"DELETE FROM user_badges WHERE user_id IN (SELECT id FROM travelers WHERE linked_account_id = {id})"),
                XpTransactions: await Sql($"DELETE FROM xp_transactions WHERE user_id IN (SELECT id FROM travelers WHERE linked_account_id = {id})"),
                Profiles: await Sql($"DELETE FROM user_gamification_profiles WHERE user_id IN (SELECT id FROM travelers WHERE linked_account_id = {id})"),
                Checkins: await Sql($"DELETE FROM checkin_records WHERE traveler_id IN (SELECT id FROM travelers WHERE linked_account_id = {id})"),
                IpLinks: await Sql($"DELETE FROM chat_ip_accounts WHERE traveler_id IN (SELECT id FROM travelers WHERE linked_account_id = {id})"),
                Requests: await Sql($"""
                    UPDATE customer_requests SET name = {RemovedName}, email = {anonEmail}, phone = NULL, account_email = NULL
                    WHERE traveler_id IN (SELECT id FROM travelers WHERE linked_account_id = {id})
                       OR lower(email) = {oldEmail} OR lower(account_email) = {oldEmail}
                    """),
                AnalyticsUnlinked: await Sql($"UPDATE analytics_events SET traveler_id = NULL WHERE traveler_id IN (SELECT id FROM travelers WHERE linked_account_id = {id})"));

            await db.SaveChangesAsync(ct); // acc đã Anonymize
            await tx.CommitAsync(ct);
            return counts;
        });
    }
}
