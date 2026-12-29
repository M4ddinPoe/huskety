using Huskety.Server.Application.Reminders;

namespace Huskety.Server.Application.Abstractions;

/// <summary>
/// Zustellungen von Erinnerungen per ntfy (Tabelle <c>reminder_deliveries</c>). Alle Methoden sind sicher, wenn mehrere
/// Server-Instanzen gleichzeitig laufen: Anlegen nutzt den eindeutigen Schluessel, Uebernehmen sperrt die Zeilen.
/// </summary>
public interface IReminderDeliveryStore
{
    /// <summary>
    /// Offene Aufgaben mit Erinnerung zwischen <paramref name="earliest"/> und <paramref name="latest"/> (lokale Zeit), deren
    /// Konto eine nutzbare ntfy-Anbindung hat und nicht gesperrt ist und fuer die es noch keine Zustellung gibt.
    /// </summary>
    Task<IReadOnlyList<ReminderCandidate>> FindCandidatesAsync(
        DateTime earliest, DateTime latest, bool hasDefaultServer, CancellationToken cancellationToken);

    /// <summary>Legt Zustellungen an, die ab <paramref name="now"/> faellig sind. Vorhandene bleiben unveraendert.</summary>
    Task AddAsync(IReadOnlyList<ReminderKey> keys, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>
    /// Uebernimmt bis zu <paramref name="limit"/> faellige Zustellungen mit weniger als <c>retryDelays.Count</c> Versuchen,
    /// zaehlt den Versuch und setzt den naechsten auf <paramref name="now"/> plus <c>retryDelays[bisherige Versuche]</c>.
    /// Zeilen, die eine andere Instanz gerade uebernimmt, werden uebersprungen.
    /// </summary>
    Task<IReadOnlyList<ClaimedReminder>> ClaimAsync(
        DateTimeOffset now, IReadOnlyList<TimeSpan> retryDelays, int limit, CancellationToken cancellationToken);

    /// <summary>Schreibt die Ergebnisse und den letzten Fehler der Anbindungen in einer Transaktion.</summary>
    Task FinishAsync(IReadOnlyList<ReminderOutcome> outcomes, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Entfernt Zustellungen, die vor <paramref name="before"/> angelegt wurden.</summary>
    Task PruneAsync(DateTimeOffset before, CancellationToken cancellationToken);
}
