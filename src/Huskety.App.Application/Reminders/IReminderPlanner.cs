namespace Huskety.App.Application.Reminders;

/// <summary>
/// Legt fest, welche Erinnerung wann faellig ist, gemeinsam fuer Android und Desktop. Beruecksichtigt werden nur offene
/// Aufgaben ausserhalb des Papierkorbs (weder die Aufgabe noch ihre Liste geloescht) mit gesetzter Erinnerung.
/// Die Erinnerung ist lokale Zeit ohne Zeitzone und wird in der aktuellen Zeitzone des Geraets (<see cref="TimeProvider.LocalTimeZone"/>)
/// zu einem Zeitpunkt. Faellt sie in eine Zeitumstellungsluecke, gilt die erste gueltige Zeit danach; gibt es sie bei der
/// Rueckstellung doppelt, gilt das erste Auftreten.
/// </summary>
public interface IReminderPlanner
{
    /// <summary>So weit plant <see cref="GetUpcomingAsync"/> voraus.</summary>
    public const int UpcomingDays = 30;

    /// <summary>Alle Erinnerungen nach jetzt bis einschliesslich jetzt plus <see cref="UpcomingDays"/> Tage, nach Zeitpunkt sortiert.</summary>
    Task<IReadOnlyList<PlannedReminderDto>> GetUpcomingAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Alle verpassten Erinnerungen von jetzt minus <paramref name="window"/> bis einschliesslich jetzt, nach Zeitpunkt sortiert.
    /// Die Zeitraeume der Plattformen stehen in <see cref="MissedReminderWindows"/>.
    /// </summary>
    Task<IReadOnlyList<PlannedReminderDto>> GetMissedAsync(TimeSpan window, CancellationToken cancellationToken);
}
