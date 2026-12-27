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

    /// <summary>Zeitpunkt der Sperre, null wenn das Konto nicht gesperrt ist.</summary>
    public DateTimeOffset? LockedAt { get; private set; }

    /// <summary>Das Passwort ist ein Einmal-Passwort und muss bei der naechsten Anmeldung geaendert werden.</summary>
    public bool MustChangePassword { get; private set; }

    /// <summary>Aendert sich bei Sperre, Zuruecksetzen sowie Rollen- und Passwortwechsel und beendet so offene Verwaltungs-Sitzungen.</summary>
    public string SecurityStamp { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public bool IsLocked => LockedAt is not null;

    public static string Normalize(string userName) => userName.Trim().ToUpperInvariant();

    public static User Create(
        string userName,
        string passwordHash,
        UserRole role,
        DateTimeOffset now,
        bool mustChangePassword = false) => new()
        {
            Id = Guid.CreateVersion7(now),
            UserName = userName.Trim(),
            NormalizedUserName = Normalize(userName),
            PasswordHash = passwordHash,
            Role = role,
            MustChangePassword = mustChangePassword,
            SecurityStamp = NewStamp(),
            CreatedAt = now,
            UpdatedAt = now,
        };

    public void Lock(DateTimeOffset now)
    {
        LockedAt ??= now;
        Touch(now);
    }

    public void Unlock(DateTimeOffset now)
    {
        LockedAt = null;
        Touch(now);
    }

    public void ChangeRole(UserRole role, DateTimeOffset now)
    {
        Role = role;
        Touch(now);
    }

    /// <summary>Setzt ein Einmal-Passwort, das bei der naechsten Anmeldung geaendert werden muss.</summary>
    public void ResetPassword(string passwordHash, DateTimeOffset now)
    {
        PasswordHash = passwordHash;
        MustChangePassword = true;
        Touch(now);
    }

    /// <summary>Setzt das vom Nutzer gewaehlte Passwort.</summary>
    public void ChangePassword(string passwordHash, DateTimeOffset now)
    {
        PasswordHash = passwordHash;
        MustChangePassword = false;
        Touch(now);
    }

    /// <summary>Setzt die Zeitzone (IANA-Name) oder mit <c>null</c> zurueck auf die des Servers. Beendet keine Sitzungen.</summary>
    public void ChangeTimeZone(string? timeZone, DateTimeOffset now)
    {
        TimeZone = timeZone;
        UpdatedAt = now;
    }

    private static string NewStamp() => Guid.NewGuid().ToString("N");

    private void Touch(DateTimeOffset now)
    {
        SecurityStamp = NewStamp();
        UpdatedAt = now;
    }
}
