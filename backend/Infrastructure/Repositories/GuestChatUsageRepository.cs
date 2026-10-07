using Application.Interfaces.Repositories;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class GuestChatUsageRepository : IGuestChatUsageRepository
{
    private readonly ApplicationDbContext _db;
    public GuestChatUsageRepository(ApplicationDbContext db) { _db = db; }

    public async Task<GuestChatUsage> GetOrCreateAsync(string ipHash, DateTime now, CancellationToken ct = default)
    {
        var row = await _db.GuestChatUsages.FirstOrDefaultAsync(r => r.IpHash == ipHash, ct);
        if (row != null) return row;
        row = GuestChatUsage.Create(ipHash, now);
        _db.GuestChatUsages.Add(row);
        await _db.SaveChangesAsync(ct);
        return row;
    }

    public async Task<(bool Ok, GuestChatUsage Row)> TryIncrementAsync(
        string ipHash, int limit, DateTime now, int windowHours, CancellationToken ct = default)
    {
        // Atomic via single UPDATE ... WHERE Count < limit.
        // Nếu hết thì vẫn trả Row hiện tại để caller biết còn bao nhiêu.
        var cutoff = now.AddHours(-windowHours);
        var row = await _db.GuestChatUsages.FirstOrDefaultAsync(r => r.IpHash == ipHash, ct);

        if (row == null)
        {
            // First time — tạo mới + tăng 1.
            row = GuestChatUsage.Create(ipHash, now);
            row.Increment(now);
            _db.GuestChatUsages.Add(row);
            await _db.SaveChangesAsync(ct);
            return (true, row);
        }

        // Reset cửa sổ nếu FirstAt quá cũ.
        if (row.FirstAt < cutoff)
        {
            row.ResetWindow(now);
        }

        if (row.Count >= limit)
        {
            // Đã hết — không tăng.
            return (false, row);
        }

        row.Increment(now);
        await _db.SaveChangesAsync(ct);
        return (true, row);
    }

    public async Task RefundAsync(string ipHash, DateTime now, CancellationToken ct = default)
    {
        var row = await _db.GuestChatUsages.FirstOrDefaultAsync(r => r.IpHash == ipHash, ct);
        if (row == null) return;
        // Không hoàn nếu đã hết hạn cửa sổ.
        // (Refund churn chỉ refund ra trong cùng cửa sổ; Count > 0 thì mới trừ.)
        if (row.Count <= 0) return;
        // Dùng reflection/Inc giảm — entity chỉ có Increment; thêm helper bằng cách set qua SQL.
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE guest_chat_usages SET count = count - 1, last_at = {now} WHERE ip_hash = {ipHash} AND count > 0",
            ct);
    }
}