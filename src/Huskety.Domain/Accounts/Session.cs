namespace Huskety.Domain.Accounts;

/// <summary>Anmeldung eines Geraets. Vom Token ist nur der Hash gespeichert.</summary>
public sealed class Session
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(90);

    private Session()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset LastUsedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public static Session Start(Guid userId, string tokenHash, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        UserId = userId,
        TokenHash = tokenHash,
        CreatedAt = now,
        LastUsedAt = now,
        ExpiresAt = now + Lifetime,
    };

    /// <summary>Verlaengert die Sitzung bei jeder Nutzung wieder auf die volle Laufzeit.</summary>
    public void Extend(DateTimeOffset now)
    {
        LastUsedAt = now;
        ExpiresAt = now + Lifetime;
    }
}
