using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;

namespace Huskety.App.Tests.Reminders;

internal sealed class FakeReminderNotifier : IReminderNotifier
{
    public List<ReminderNoticeDto> Notified { get; } = [];

    public Task NotifyAsync(ReminderNoticeDto notice, CancellationToken cancellationToken)
    {
        Notified.Add(notice);
        return Task.CompletedTask;
    }
}
