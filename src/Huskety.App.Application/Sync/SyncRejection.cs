namespace Huskety.App.Application.Sync;

/// <summary>
/// Eine vom Server abgelehnte Aenderung. <paramref name="Field"/> ist der Feldname der API, <paramref name="Reason"/> der Schluessel des Servers.
/// Sie bleibt in der Liste "Nicht abgeglichen", bis der Nutzer sie erneut sendet oder verwirft.
/// </summary>
public sealed record SyncRejection(string Kind, Guid Id, string Field, string Reason)
{
    /// <summary>Endgueltige Gruende (Eintrag endgueltig entfernt oder nie vorhanden): Erneutes Senden hilft nie, die App verwirft sie selbst.</summary>
    public bool IsFinal => Reason is "purged" or "unknown";
}
