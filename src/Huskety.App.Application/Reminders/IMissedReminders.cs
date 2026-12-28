namespace Huskety.App.Application.Reminders;

/// <summary>
/// Desktop (US-502b): Erinnerungen, die waehrend der letzten <see cref="MissedReminderWindows.Desktop"/> vor dem Start der App
/// faellig wurden und die dieses Geraet nie gemeldet hat. Aeltere werden still uebergangen. Was ab dem Start faellig wird,
/// meldet <see cref="IDesktopReminders"/>.
/// </summary>
public interface IMissedReminders
{
    /// <summary>Die verpassten Erinnerungen nach Zeitpunkt, nur offene Aufgaben ausserhalb des Papierkorbs.</summary>
    Task<IReadOnlyList<MissedReminderDto>> FindAsync(CancellationToken cancellationToken);

    /// <summary>Merkt die <paramref name="reminders"/> als gemeldet, damit sie beim naechsten Start nicht wieder erscheinen.</summary>
    Task MarkShownAsync(IReadOnlyCollection<MissedReminderDto> reminders, CancellationToken cancellationToken);
}
