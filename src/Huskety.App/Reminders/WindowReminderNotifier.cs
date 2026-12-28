using Avalonia.Threading;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;
using Huskety.App.ViewModels.Reminders;

namespace Huskety.App.Reminders;

/// <summary>Meldet eine Erinnerung als Leiste im Fenster (Windows, macOS; Linux ohne Benachrichtigungsdienst).</summary>
internal sealed class WindowReminderNotifier(ReminderBannersViewModel banners) : IReminderNotifier
{
    public Task NotifyAsync(ReminderNoticeDto notice, CancellationToken cancellationToken) =>
        Dispatcher.UIThread.InvokeAsync(() => banners.Show(notice), DispatcherPriority.Normal, cancellationToken).GetTask();
}
