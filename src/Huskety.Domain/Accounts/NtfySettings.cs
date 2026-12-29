namespace Huskety.Domain.Accounts;

/// <summary>
/// ntfy-Anbindung eines Kontos, hoechstens eine je Konto. Nur auf dem Server, wird nicht abgeglichen.
/// Das Token liegt nur verschluesselt vor (<see cref="ProtectedToken"/>) und wird nie ausgeliefert.
/// </summary>
public sealed class NtfySettings
{
    public const int MaxServerUrlLength = 2000;
    public const int MaxTopicLength = 64;
    public const int MaxTokenLength = 200;

    private NtfySettings()
    {
    }

    public Guid UserId { get; private set; }

    /// <summary>Eigene Adresse des ntfy-Servers; ohne sie gilt die Standardadresse des Huskety-Servers.</summary>
    public string? ServerUrl { get; private set; }

    public string Topic { get; private set; } = string.Empty;

    /// <summary>Mit Data Protection verschluesseltes Zugriffstoken fuer ntfy, leer ohne Token.</summary>
    public string? ProtectedToken { get; private set; }

    /// <summary>Erinnerungen ohne Aufgabentitel senden.</summary>
    public bool HideTitle { get; private set; }

    /// <summary>Problem-Type des letzten fehlgeschlagenen Versands, leer nach einem erfolgreichen.</summary>
    public string? LastError { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static NtfySettings Create(Guid userId, string? serverUrl, string topic, bool hideTitle, DateTimeOffset now) => new()
    {
        UserId = userId,
        ServerUrl = serverUrl,
        Topic = topic,
        HideTitle = hideTitle,
        UpdatedAt = now,
    };

    /// <summary>Ein Thema besteht wie bei ntfy aus 1 bis 64 Buchstaben, Ziffern, <c>-</c> und <c>_</c>.</summary>
    public static bool IsValidTopic(string? topic) =>
        topic is { Length: > 0 and <= MaxTopicLength } && topic.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    /// <summary>Eine absolute http(s)-Adresse ohne Anmeldedaten, Abfrage und Fragment.</summary>
    public static bool IsValidServerUrl(string? serverUrl) =>
        serverUrl is { Length: > 0 and <= MaxServerUrlLength }
        && Uri.TryCreate(serverUrl, UriKind.Absolute, out var url)
        && url.Scheme is "http" or "https"
        && url.UserInfo.Length == 0
        && url.Query.Length == 0
        && url.Fragment.Length == 0;

    /// <summary>Uebernimmt neue Einstellungen. Ein alter Fehler gilt damit nicht mehr.</summary>
    public void Change(string? serverUrl, string topic, bool hideTitle, DateTimeOffset now)
    {
        ServerUrl = serverUrl;
        Topic = topic;
        HideTitle = hideTitle;
        LastError = null;
        UpdatedAt = now;
    }

    /// <summary>Setzt das verschluesselte Token, <c>null</c> entfernt es.</summary>
    public void ChangeToken(string? protectedToken) => ProtectedToken = protectedToken;
}
