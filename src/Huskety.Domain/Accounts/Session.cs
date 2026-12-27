namespace Huskety.Domain.Accounts;

/// <summary>Anmeldung eines Geraets. Vom Token ist nur der Hash gespeichert.</summary>
public sealed class Session
{
    public const int MaxDeviceNameLength = 100;

    public const string UnknownDevice = "Unbekanntes Gerät";

    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(90);

    private Session()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public string DeviceName { get; private set; } = UnknownDevice;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset LastUsedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public static Session Start(Guid userId, string tokenHash, DateTimeOffset now, string? deviceName = null) => new()
    {
        DeviceName = NormalizeDeviceName(deviceName),
        Id = Guid.CreateVersion7(now),
        UserId = userId,
        TokenHash = tokenHash,
        CreatedAt = now,
        LastUsedAt = now,
        ExpiresAt = now + Lifetime,
    };

    /// <summary>Trimmt und kuerzt auf 100 Zeichen; leer wird zu "Unbekanntes Geraet".</summary>
    public static string NormalizeDeviceName(string? deviceName)
    {
        var trimmed = deviceName?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return UnknownDevice;
        }

        return trimmed.Length > MaxDeviceNameLength ? trimmed[..MaxDeviceNameLength].TrimEnd() : trimmed;
    }

    /// <summary>Verlaengert die Sitzung bei jeder Nutzung wieder auf die volle Laufzeit.</summary>
    public void Extend(DateTimeOffset now)
    {
        LastUsedAt = now;
        ExpiresAt = now + Lifetime;
    }
}
