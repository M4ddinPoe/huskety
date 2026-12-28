using Huskety.App.Application.Reminders;

namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Meldet eine faellige Erinnerung. Der Alarm des Geraets ruft sie ueber <see cref="IReminderAlarms.FireAsync"/> auf.
/// Umsetzungen schreiben nie Titel oder andere Inhalte der Aufgabe ins Log.
/// </summary>
public interface IReminderNotifier
{
    Task NotifyAsync(PlannedReminderDto reminder, CancellationToken cancellationToken);
}
