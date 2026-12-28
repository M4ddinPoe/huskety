using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;

namespace Huskety.App.Tests.Reminders;

internal sealed class FakeReminderNotifier : IReminderNotifier
{
    public List<PlannedReminderDto> Notified { get; } = [];

    public Task NotifyAsync(PlannedReminderDto reminder, CancellationToken cancellationToken)
    {
        Notified.Add(reminder);
        return Task.CompletedTask;
    }
}
