using Domain.Enums;

namespace Domain.Entities;

public class XpTransaction
{
    public Guid Id { get; private set; }
    /// <summary>Traveler id — FK to UserGamificationProfile.UserId (F-026).</summary>
    public Guid UserId { get; private set; }
    public int Amount { get; private set; }
    public XpSource Source { get; private set; }
    public DateTime Timestamp { get; private set; }

    // EF Core
    protected XpTransaction() { }

    /// <param name="userId">Traveler id (UserGamificationProfile.UserId).</param>
    public static XpTransaction Create(Guid userId, int amount, XpSource source)
    {
        return new XpTransaction
        {
            Id = Guid.CreateVersion7(),
            UserId = userId, // 'user_id' column, FK to user_gamification_profiles.user_id
            Amount = amount,
            Source = source,
            Timestamp = DateTime.UtcNow
        };
    }
}

