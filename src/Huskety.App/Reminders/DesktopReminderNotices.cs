using Huskety.App.Application.Abstractions;
using Huskety.App.ViewModels.Reminders;

namespace Huskety.App.Reminders;

/// <summary>
/// Meldungen am Desktop (US-502a), einmal im Kopf angelegt, damit Leisten und "einmal geloggt" den Neuaufbau der Dienste
/// ueberstehen. Ohne <c>system</c> (Windows, macOS) erscheint jede Erinnerung als Leiste im Fenster, sonst zuerst als
/// Systemmeldung und nur ersatzweise im Fenster.
/// </summary>
public sealed class DesktopReminderNotices
{
    public DesktopReminderNotices(IReminderNotifier? system = null, Action<Guid, Guid>? openTask = null)
    {
        Banners = new ReminderBannersViewModel(openTask);
        var window = new WindowReminderNotifier(Banners);
        Notifier = system is null ? window : new FallbackReminderNotifier(system, window);
    }

    public ReminderBannersViewModel Banners { get; }

    public IReminderNotifier Notifier { get; }
}
