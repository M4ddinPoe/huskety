namespace Huskety.Server.Application.Auth;

/// <summary>
/// Bremst das Erraten von Passwoertern: hoechstens 5 Fehlversuche je Konto in 15 Minuten, danach wachsende
/// Wartezeit (docs/festlegungen.md). Gilt auch fuer unbekannte Konten, damit die Sperre nichts verraet.
/// </summary>
public interface ILoginThrottle
{
    /// <summary>
    /// Zaehlt den Versuch vorab als Fehlversuch, damit parallele Anfragen die Grenze nicht umgehen.
    /// Liefert die restliche Wartezeit, wenn das Konto gesperrt ist, sonst null.
    /// </summary>
    TimeSpan? TryEnter(string account);

    /// <summary>Vergisst alle Fehlversuche nach einer erfolgreichen Anmeldung.</summary>
    void Reset(string account);
}
