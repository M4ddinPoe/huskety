namespace Huskety.Domain.Accounts;

/// <summary>Server-Konto. Angemeldet wird mit dem Benutzernamen, Gross- und Kleinschreibung egal.</summary>
public sealed class User
{
    private User()
    {
    }

    public Guid Id { get; private set; }

    public string UserName { get; private set; } = string.Empty;

    public string NormalizedUserName { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    /// <summary>IANA-Name der Zeitzone, solange nichts gesetzt ist gilt die Standardzeitzone des Servers.</summary>
    public string? TimeZone { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static string Normalize(string userName) => userName.Trim().ToUpperInvariant();

    public static User Create(string userName, string passwordHash, UserRole role, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        UserName = userName.Trim(),
        NormalizedUserName = Normalize(userName),
        PasswordHash = passwordHash,
        Role = role,
        CreatedAt = now,
        UpdatedAt = now,
    };
}
