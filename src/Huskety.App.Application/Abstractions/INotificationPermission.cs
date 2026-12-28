namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Die Erlaubnis, Meldungen zu zeigen (Android 13 und neuer: POST_NOTIFICATIONS). Erfragt wird sie erst, wenn der Nutzer eine
/// Erinnerung setzt, nicht beim Start. Koepfe ohne solche Erlaubnis registrieren keine Umsetzung.
/// </summary>
public interface INotificationPermission
{
    /// <summary>Fragt einmalig nach, solange die Erlaubnis fehlt; wartet nicht auf die Antwort.</summary>
    void RequestOnce();
}
