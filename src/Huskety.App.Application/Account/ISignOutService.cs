namespace Huskety.App.Application.Account;

/// <summary>
/// US-410: Vollstaendiges Abmelden. Danach sind keine Daten des Kontos mehr auf dem Geraet, es werden keine Erinnerungen
/// mehr geplant und die App laeuft im lokalen Modus ohne Daten.
/// </summary>
public interface ISignOutService
{
    /// <summary>
    /// Wie viele Aenderungen noch nicht beim Server sind: ausstehende und abgelehnte, ueber die der Nutzer noch nicht
    /// entschieden hat. Ist die Zahl groesser als 0, warnt die Oberflaeche vor dem Abmelden.
    /// </summary>
    Task<int> CountUnsentAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Haelt den Abgleich an, loescht die lokale Datenbank, widerruft das Sitzungstoken beim Server (ohne Verbindung nur lokal)
    /// und entfernt es vom Geraet. Scheitert das Loeschen, bleibt das Konto angemeldet und der Fehler wird geworfen.
    /// </summary>
    Task SignOutAsync(CancellationToken cancellationToken);
}
