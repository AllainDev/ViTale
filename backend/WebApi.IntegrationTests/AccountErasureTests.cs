using System.Net;
using System.Net.Http.Json;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Infrastructure.Persistence;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace WebApi.IntegrationTests;

/// <summary>V4-27: xoá vĩnh viễn tài khoản xoá chat / check-in / tem / XP, ẩn liên hệ trong phiếu, giữ chứng từ tiền; dọn chat + GPS &gt; 12 tháng.</summary>
[Collection("api")]
public class AccountErasureTests
{
    private readonly ViTaleApiFactory _factory;
    public AccountErasureTests(ViTaleApiFactory factory) => _factory = factory;

    private sealed record Seeded(Guid AccountId, string Email, Guid[] Travelers, Guid RequestByTraveler, Guid RequestByEmail, Guid OrderId, Guid SubscriptionId);

    private sealed record Counts(int Sessions, int Messages, int Checkins, int UserStamps, int Stamps, int Badges, int Xp, int Profiles, int IpLinks);

    private static async Task<Guid> CheckpointAsync(ApplicationDbContext db)
    {
        var id = await db.Checkpoints.Select(c => c.Id).FirstOrDefaultAsync();
        if (id != Guid.Empty) return id;
        var cp = Checkpoint.Create("Erasure Spot", 10.5m, 106.5m, 100, "Region");
        db.Checkpoints.Add(cp);
        await db.SaveChangesAsync();
        return cp.Id;
    }

    /// <summary>1 tài khoản, 2 traveler liên kết: chat 3 tin, 2 check-in GPS + tem + huy hiệu + XP, 2 phiếu, 1 đơn paid + gói.</summary>
    private Task<Seeded> SeedAsync() => _factory.WithDbAsync(async db =>
    {
        var email = $"itest-erase-{Guid.NewGuid():N}@example.com";
        var acc = PassportAccount.CreateWithEmailPassword(email, "x", "Erase Me");
        db.PassportAccounts.Add(acc);
        var t1 = Traveler.CreateAnonymous($"erase-{Guid.NewGuid():N}"[..20]);
        var t2 = Traveler.CreateAnonymous($"erase-{Guid.NewGuid():N}"[..20]);
        t1.LinkAccount(acc.Id);
        t2.LinkAccount(acc.Id);
        db.Travelers.AddRange(t1, t2);
        var checkpointId = await CheckpointAsync(db);
        var badgeId = Guid.CreateVersion7();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO badges (id, name, image_url, condition_type, condition_value) VALUES ({badgeId}, 'Erase badge', '/b.png', 'CheckpointCount', '{{}}'::jsonb)");

        var session = ChatSession.Create(t1.Id);
        db.ChatSessions.Add(session);
        foreach (var t in new[] { t1, t2 })
        {
            db.CheckinRecords.Add(CheckinRecord.CreateGamificationCheckin(t.Id, checkpointId, 21.0285, 105.8542, 12.5, 10));
            db.UserGamificationProfiles.Add(UserGamificationProfile.Create(t.Id));
            db.UserStamps.Add(UserStamp.Create(t.Id, checkpointId));
            db.XpTransactions.Add(XpTransaction.Create(t.Id, 10, XpSource.Checkin));
        }
        db.UserBadges.Add(new UserBadge(t1.Id, badgeId));
        db.Stamps.Add(Stamp.Create(t2.Id, checkpointId, "/s.png"));

        CustomerRequest Request(string contact, Guid? travelerId) => CustomerRequest.Create(
            "VT-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(), RequestType.Other, "Erase Me", contact, "+84901234567", "email",
            "vi", "Nội dung phiếu giữ lại.", null, null, null, null, null, travelerId, DateOnly.FromDateTime(DateTime.UtcNow));
        var byTraveler = Request($"contact-{Guid.NewGuid():N}@example.com", t2.Id);
        var byEmail = Request(email, null);
        db.CustomerRequests.AddRange(byTraveler, byEmail);

        var now = DateTime.UtcNow;
        var order = PaymentOrder.Create(t1.Id, acc.Id, "paypal", "USD", 499, "vi", now, now.AddHours(3),
            ("VTL" + Guid.NewGuid().ToString("N")[..8]).ToUpperInvariant(), now);
        db.PaymentOrders.Add(order);
        var sub = PremiumSubscription.CreatePaid(t1.Id, now, 30, $"txn-{Guid.NewGuid():N}", now);
        db.PremiumSubscriptions.Add(sub);
        await db.SaveChangesAsync();

        foreach (var text in new[] { "q1", "a1", "q2" })
            db.ChatMessages.Add(ChatMessage.Create(session.Id, MessageRole.User, text));
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE payment_orders SET status = 'paid' WHERE id = {order.Id}");
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO chat_ip_accounts (ip_hash, traveler_id, last_seen_at) VALUES ({"erase-" + Guid.NewGuid().ToString("N")}, {t1.Id}, now())");
        return new Seeded(acc.Id, email, [t1.Id, t2.Id], byTraveler.Id, byEmail.Id, order.Id, sub.Id);
    });

    private Task<Counts> CountAsync(Guid[] ids) => _factory.WithDbAsync(async db => new Counts(
        await db.ChatSessions.CountAsync(x => ids.Contains(x.TravelerId)),
        await db.ChatMessages.CountAsync(m => db.ChatSessions.Any(s => s.Id == m.SessionId && ids.Contains(s.TravelerId))),
        await db.CheckinRecords.CountAsync(x => ids.Contains(x.TravelerId)),
        await db.UserStamps.CountAsync(x => ids.Contains(x.UserId)),
        await db.Stamps.CountAsync(x => ids.Contains(x.TravelerId)),
        await db.UserBadges.CountAsync(x => ids.Contains(x.UserId)),
        await db.XpTransactions.CountAsync(x => ids.Contains(x.UserId)),
        await db.UserGamificationProfiles.CountAsync(x => ids.Contains(x.UserId)),
        await db.ChatIpAccounts.CountAsync(x => ids.Contains(x.TravelerId))));

    private static readonly Counts Full = new(Sessions: 1, Messages: 3, Checkins: 2, UserStamps: 2, Stamps: 1, Badges: 1, Xp: 2, Profiles: 2, IpLinks: 1);

    [Fact]
    public async Task Anonymize_ErasesTravelerData_HidesRequestContacts_KeepsPayments()
    {
        var me = await SeedAsync();
        var other = await SeedAsync();
        (await CountAsync(me.Travelers)).Should().Be(Full);
        var (admin, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);

        (await admin.DeleteAsync($"/api/v1/admin/users/{me.AccountId}")).IsSuccessStatusCode.Should().BeTrue();
        var res = await admin.PostAsJsonAsync($"/api/v1/admin/users/{me.AccountId}/anonymize", new { confirm = "XOA VINH VIEN" });
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());

        (await CountAsync(me.Travelers)).Should().Be(new Counts(0, 0, 0, 0, 0, 0, 0, 0, 0));
        (await CountAsync(other.Travelers)).Should().Be(Full, "dữ liệu tài khoản khác không bị đụng");

        var requests = await _factory.WithDbAsync(db => db.CustomerRequests
            .Where(r => r.Id == me.RequestByTraveler || r.Id == me.RequestByEmail || r.Id == other.RequestByEmail).ToListAsync());
        foreach (var r in requests.Where(r => r.Id != other.RequestByEmail))
        {
            r.Name.Should().Be(AccountDataEraser.RemovedName);
            r.Email.Should().Be($"deleted-{me.AccountId:N}@anonymized.invalid");
            r.Phone.Should().BeNull();
            r.AccountEmail.Should().BeNull();
            r.Message.Should().Be("Nội dung phiếu giữ lại.");
        }
        requests.Single(r => r.Id == other.RequestByEmail).Should().Match<CustomerRequest>(r =>
            r.Email == other.Email && r.Name == "Erase Me" && r.Phone != null);

        var kept = await _factory.WithDbAsync(async db => (
            Order: await db.PaymentOrders.Where(o => o.Id == me.OrderId).Select(o => new { o.Status, o.AmountMinor, o.TravelerId }).SingleAsync(),
            Sub: await db.PremiumSubscriptions.CountAsync(s => s.Id == me.SubscriptionId),
            Travelers: await db.Travelers.CountAsync(t => me.Travelers.Contains(t.Id))));
        kept.Order.Status.Should().Be(PaymentOrder.Statuses.Paid);
        kept.Order.AmountMinor.Should().Be(499);
        kept.Sub.Should().Be(1);
        kept.Travelers.Should().Be(2, "dòng traveler giữ (payment_orders tham chiếu)");

        var again = await admin.PostAsJsonAsync($"/api/v1/admin/users/{me.AccountId}/anonymize", new { confirm = "XOA VINH VIEN" });
        again.StatusCode.Should().Be(HttpStatusCode.OK, "chạy lại lần 2 không lỗi");
    }

    [Fact]
    public async Task Anonymize_UnlinksAnalyticsEvents_KeepsRows()
    {
        var me = await SeedAsync();
        var evId = await _factory.WithDbAsync(async db =>
        {
            var ev = AnalyticsEvent.CreateServer("chat_ask", me.Travelers[0], new Dictionary<string, string?>(), DateTime.UtcNow);
            db.AnalyticsEvents.Add(ev);
            await db.SaveChangesAsync();
            return ev.Id;
        });
        var (admin, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);

        (await admin.DeleteAsync($"/api/v1/admin/users/{me.AccountId}")).IsSuccessStatusCode.Should().BeTrue();
        var res = await admin.PostAsJsonAsync($"/api/v1/admin/users/{me.AccountId}/anonymize", new { confirm = "XOA VINH VIEN" });
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());

        var row = await _factory.WithDbAsync(db => db.AnalyticsEvents.AsNoTracking().SingleAsync(e => e.Id == evId));
        row.TravelerId.Should().BeNull();
    }

    [Fact]
    public async Task Cleanup_KeepsAnalyticsEventsOlderThan90Days()
    {
        var evId = await _factory.WithDbAsync(async db =>
        {
            var ev = AnalyticsEvent.CreateServer("chat_ask", null, new Dictionary<string, string?>(), DateTime.UtcNow.AddDays(-200));
            db.AnalyticsEvents.Add(ev);
            await db.SaveChangesAsync();
            return ev.Id;
        });

        await new MaintenanceCleanupService(_factory.Services.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<MaintenanceCleanupService>.Instance).RunOnceAsync(default);

        (await _factory.WithDbAsync(db => db.AnalyticsEvents.CountAsync(e => e.Id == evId))).Should().Be(1);
    }

    [Fact]
    public async Task Cleanup_DeletesChatAndClearsGpsOlderThan12Months()
    {
        var ids = await _factory.WithDbAsync(async db =>
        {
            var t = Traveler.CreateAnonymous($"retain-{Guid.NewGuid():N}"[..20]);
            db.Travelers.Add(t);
            var checkpointId = await CheckpointAsync(db);
            var session = ChatSession.Create(t.Id);
            var emptyOld = ChatSession.Create(t.Id);
            db.ChatSessions.AddRange(session, emptyOld);
            var oldCheckin = CheckinRecord.CreateGamificationCheckin(t.Id, checkpointId, 21.0285, 105.8542, 8, 10);
            var newCheckin = CheckinRecord.CreateGamificationCheckin(t.Id, checkpointId, 21.03, 105.85, 9, 10);
            db.CheckinRecords.AddRange(oldCheckin, newCheckin);
            db.UserGamificationProfiles.Add(UserGamificationProfile.Create(t.Id));
            db.UserStamps.Add(UserStamp.Create(t.Id, checkpointId));
            await db.SaveChangesAsync();
            var oldMsg = ChatMessage.Create(session.Id, MessageRole.User, "13 months");
            var newMsg = ChatMessage.Create(session.Id, MessageRole.User, "11 months");
            db.ChatMessages.AddRange(oldMsg, newMsg);
            await db.SaveChangesAsync();

            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE chat_messages SET created_at = now() - interval '13 months' WHERE id = {oldMsg.Id}");
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE chat_messages SET created_at = now() - interval '11 months' WHERE id = {newMsg.Id}");
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE chat_sessions SET started_at = now() - interval '13 months' WHERE id IN ({session.Id}, {emptyOld.Id})");
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE checkin_records SET created_at = now() - interval '13 months' WHERE id = {oldCheckin.Id}");
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE checkin_records SET created_at = now() - interval '11 months' WHERE id = {newCheckin.Id}");
            return (Traveler: t.Id, Session: session.Id, EmptyOld: emptyOld.Id, OldMsg: oldMsg.Id, NewMsg: newMsg.Id, OldCheckin: oldCheckin.Id, NewCheckin: newCheckin.Id);
        });

        await new MaintenanceCleanupService(_factory.Services.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<MaintenanceCleanupService>.Instance).RunOnceAsync(default);

        var after = await _factory.WithDbAsync(async db => (
            Messages: await db.ChatMessages.Where(m => m.Id == ids.OldMsg || m.Id == ids.NewMsg).Select(m => m.Id).ToListAsync(),
            Sessions: await db.ChatSessions.Where(s => s.Id == ids.Session || s.Id == ids.EmptyOld).Select(s => s.Id).ToListAsync(),
            Old: await db.CheckinRecords.SingleAsync(c => c.Id == ids.OldCheckin),
            New: await db.CheckinRecords.SingleAsync(c => c.Id == ids.NewCheckin),
            Stamps: await db.UserStamps.CountAsync(s => s.UserId == ids.Traveler)));

        after.Messages.Should().Equal(ids.NewMsg);
        after.Sessions.Should().Equal([ids.Session], "phiên còn tin nhắn 11 tháng giữ; phiên cũ rỗng xoá");
        after.Old.Latitude.Should().Be(0);
        after.Old.Longitude.Should().Be(0);
        after.Old.Accuracy.Should().BeNull();
        after.Old.XpAwarded.Should().Be(10, "giữ bản ghi check-in, chỉ bỏ toạ độ");
        after.New.Latitude.Should().BeApproximately(21.03, 1e-6);
        after.New.Accuracy.Should().Be(9);
        after.Stamps.Should().Be(1);
    }
}
