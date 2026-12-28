namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Fragt nach der Erlaubnis, Meldungen zu zeigen (Android 13 und neuer: POST_NOTIFICATIONS). Erfragt wird sie erst, wenn der
/// Nutzer eine Erinnerung setzt, nicht beim Start. Koepfe ohne solche Erlaubnis registrieren keine Umsetzung.
/// </summary>
public interface INotificationPrompt
{
    /// <summary>Fragt einmalig nach, solange die Erlaubnis fehlt; wartet nicht auf die Antwort.</summary>
    void RequestOnce();
}
