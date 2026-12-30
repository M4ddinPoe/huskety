namespace Huskety.Domain.Ai;

/// <summary>
/// KI-Anbieter des Admins fuer alle Konten (OpenAI-kompatibel), hoechstens einer je Server. Nur auf dem Server,
/// wird nicht abgeglichen. Der Schluessel liegt nur verschluesselt vor (<see cref="ProtectedKey"/>) und wird nie ausgeliefert.
/// </summary>
public sealed class AiSettings
{
    /// <summary>Feste ID der einzigen Zeile.</summary>
    public const int SingletonId = 1;

    /// <summary>Vorgabe fuer die Basis-URL, solange der Admin nichts anderes speichert.</summary>
    public const string DefaultBaseUrl = "https://api.mistral.ai/v1";

    public const int MaxBaseUrlLength = 2000;
    public const int MaxModelLength = 200;
    public const int MaxKeyLength = 1000;

    private AiSettings()
    {
    }

    public int Id { get; private set; } = SingletonId;

    /// <summary>Basis-URL der OpenAI-kompatiblen API, z. B. <see cref="DefaultBaseUrl"/>.</summary>
    public string BaseUrl { get; private set; } = DefaultBaseUrl;

    /// <summary>Modell, das Bilder verarbeiten kann, z. B. <c>mistral-small-latest</c>.</summary>
    public string Model { get; private set; } = string.Empty;

    /// <summary>Mit Data Protection verschluesselter Schluessel, leer ohne Schluessel.</summary>
    public string? ProtectedKey { get; private set; }

    /// <summary>Ob Nutzer eigene KI-Zugaenge hinterlegen duerfen (docs/festlegungen.md, "Ausgehende Verbindungen").</summary>
    public bool AllowOwnProviders { get; private set; } = true;

    public DateTimeOffset UpdatedAt { get; private set; }

    public static AiSettings Create(string baseUrl, string model, bool allowOwnProviders, DateTimeOffset now) => new()
    {
        BaseUrl = baseUrl,
        Model = model,
        AllowOwnProviders = allowOwnProviders,
        UpdatedAt = now,
    };

    /// <summary>Eine absolute http(s)-Adresse ohne Anmeldedaten, Abfrage und Fragment.</summary>
    public static bool IsValidBaseUrl(string? baseUrl) =>
        baseUrl is { Length: > 0 and <= MaxBaseUrlLength }
        && Uri.TryCreate(baseUrl, UriKind.Absolute, out var url)
        && url.Scheme is "http" or "https"
        && url.UserInfo.Length == 0
        && url.Query.Length == 0
        && url.Fragment.Length == 0;

    /// <summary>Pflicht, hoechstens <see cref="MaxModelLength"/> Zeichen, ohne Leer- und Steuerzeichen.</summary>
    public static bool IsValidModel(string? model) =>
        model is { Length: > 0 and <= MaxModelLength } && !model.Any(c => char.IsWhiteSpace(c) || char.IsControl(c));

    /// <summary>Hoechstens <see cref="MaxKeyLength"/> Zeichen, ohne Leer- und Steuerzeichen (er landet in einem Header).</summary>
    public static bool IsValidKey(string? key) =>
        key is { Length: > 0 and <= MaxKeyLength } && !key.Any(c => char.IsWhiteSpace(c) || char.IsControl(c));

    public void Change(string baseUrl, string model, bool allowOwnProviders, DateTimeOffset now)
    {
        BaseUrl = baseUrl;
        Model = model;
        AllowOwnProviders = allowOwnProviders;
        UpdatedAt = now;
    }

    /// <summary>Setzt den verschluesselten Schluessel, <c>null</c> entfernt ihn.</summary>
    public void ChangeKey(string? protectedKey) => ProtectedKey = protectedKey;
}
