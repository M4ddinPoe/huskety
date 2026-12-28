using Huskety.App.Application.Reminders;

namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Meldet eine faellige Erinnerung. Auf Android ruft sie der Alarm des Geraets ueber <see cref="IReminderAlarms.FireAsync"/> auf,
/// am Desktop die Pruefung von <see cref="IDesktopReminders"/>. Wirft die Umsetzung, gilt die Erinnerung als nicht gemeldet.
/// Umsetzungen schreiben nie Titel oder andere Inhalte der Aufgabe ins Log.
/// </summary>
public interface IReminderNotifier
{
    Task NotifyAsync(ReminderNoticeDto notice, CancellationToken cancellationToken);
}
