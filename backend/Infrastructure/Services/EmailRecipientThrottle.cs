using System.Security.Cryptography;
using System.Text;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Services;

/// <summary>
/// V4-13 (S9): 1 địa chỉ nhận tối đa <c>EMAIL_PER_RECIPIENT_DAILY</c> (mặc định 3) thư / 24 giờ trượt từ các nguồn khách tự kích.
/// Kẻ xấu đổi IP vẫn không dùng ViTale dội thư vào hộp thư người khác được.
/// </summary>
public sealed class EmailRecipientThrottle(ApplicationDbContext db, IConfiguration config)
{
    private readonly int _limit = config.GetValue<int?>("EMAIL_PER_RECIPIENT_DAILY") ?? 3;

    internal static string Hash(string email) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant())));

    /// <summary>Còn lượt ⇒ ghi 1 lần gửi và trả true; hết ⇒ false (không gửi).</summary>
    public async Task<bool> TryAcquireAsync(string email, CancellationToken ct)
    {
        var hash = Hash(email);
        // ponytail: 2 request cùng lúc có thể cùng lọt (tối đa limit+1); 1 máy Cloud Run nên chấp nhận.
        var rows = await db.Database.SqlQuery<long>($"""
            INSERT INTO email_send_log (recipient_hash, sent_at)
            SELECT {hash}, now()
            WHERE (SELECT count(*) FROM email_send_log WHERE recipient_hash = {hash} AND sent_at > now() - interval '24 hours') < {_limit}
            RETURNING id AS "Value"
            """).ToListAsync(ct);
        return rows.Count > 0;
    }
}
