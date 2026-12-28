using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Application.Reminders;

internal sealed class ReminderPlanner(ITaskRepository tasks, ITodoListRepository lists, TimeProvider time) : IReminderPlanner
{
    public Task<IReadOnlyList<PlannedReminderDto>> GetUpcomingAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var until = now.AddDays(IReminderPlanner.UpcomingDays);
        return PlanAsync(at => at > now && at <= until, cancellationToken);
    }

    public Task<IReadOnlyList<PlannedReminderDto>> GetMissedAsync(TimeSpan window, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(window, TimeSpan.Zero);
        var now = time.GetUtcNow();
        var since = now - window;
        return PlanAsync(at => at >= since && at <= now, cancellationToken);
    }

    private async Task<IReadOnlyList<PlannedReminderDto>> PlanAsync(Func<DateTimeOffset, bool> inRange, CancellationToken cancellationToken)
    {
        var zone = time.LocalTimeZone;
        var deletedLists = (await lists.ListAsync(cancellationToken))
            .Where(list => list.Deleted.Value)
            .Select(list => list.Id)
            .ToHashSet();
        return (await tasks.ListOpenWithReminderAsync(cancellationToken))
            .Where(task => IsActive(task) && !deletedLists.Contains(task.ListId.Value))
            .Select(task => ToDto(task, task.ReminderAt.Value.GetValueOrDefault(), zone))
            .Where(reminder => inRange(reminder.At))
            .OrderBy(reminder => reminder.At)
            .ThenBy(reminder => reminder.TaskId)
            .ToList();
    }

    private static bool IsActive(TodoTask task) => !task.Deleted.Value && !task.Completed.Value && task.ReminderAt.Value is not null;

    private static PlannedReminderDto ToDto(TodoTask task, DateTime local, TimeZoneInfo zone) =>
        new(task.Id, task.Title.Value, local, LocalMoment.ToInstant(local, zone));
}
