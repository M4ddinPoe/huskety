namespace Huskety.Domain.Ai;

/// <summary>
/// Eigener KI-Zugang eines Kontos (OpenAI-kompatibel), hoechstens einer je Konto. Nur auf dem Server, wird nicht
/// abgeglichen. Der Schluessel liegt nur verschluesselt vor (<see cref="ProtectedKey"/>) und wird nie ausgeliefert.
/// Grenzen und Pruefungen wie beim Zugang des Admins (<see cref="AiSettings"/>).
/// </summary>
public sealed class OwnAiSettings
{
    private OwnAiSettings()
    {
    }

    public Guid UserId { get; private set; }

    /// <summary>Basis-URL der OpenAI-kompatiblen API.</summary>
    public string BaseUrl { get; private set; } = string.Empty;

    /// <summary>Modell, das Bilder verarbeiten kann.</summary>
    public string Model { get; private set; } = string.Empty;

    /// <summary>Mit Data Protection verschluesselter Schluessel, leer ohne Schluessel.</summary>
    public string? ProtectedKey { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static OwnAiSettings Create(Guid userId, string baseUrl, string model, DateTimeOffset now) => new()
    {
        UserId = userId,
        BaseUrl = baseUrl,
        Model = model,
        UpdatedAt = now,
    };

    public void Change(string baseUrl, string model, DateTimeOffset now)
    {
        BaseUrl = baseUrl;
        Model = model;
        UpdatedAt = now;
    }

    /// <summary>Setzt den verschluesselten Schluessel, <c>null</c> entfernt ihn.</summary>
    public void ChangeKey(string? protectedKey) => ProtectedKey = protectedKey;
}
