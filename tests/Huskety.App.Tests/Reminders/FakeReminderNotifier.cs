using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;

namespace Huskety.App.Tests.Reminders;

internal sealed class FakeReminderNotifier : IReminderNotifier
{
    public List<ReminderNoticeDto> Notified { get; } = [];

    /// <summary>Meldungen zu diesen Titeln scheitern, wie eine vom System abgelehnte Meldung.</summary>
    public HashSet<string> FailingTitles { get; } = [];

    public Task NotifyAsync(ReminderNoticeDto notice, CancellationToken cancellationToken)
    {
        if (FailingTitles.Contains(notice.Title))
        {
            throw new InvalidOperationException("Meldung abgelehnt.");
        }

        Notified.Add(notice);
        return Task.CompletedTask;
    }
}
