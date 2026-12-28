using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;

namespace Huskety.App.Tests.Reminders;

/// <summary>Merkt sich jeden gesetzten Plan; <see cref="OnReplace"/> kann einen Lauf anhalten.</summary>
internal sealed class FakeAlarmScheduler : IAlarmScheduler
{
    private readonly List<AlarmPlan> _plans = [];

    public bool CanScheduleExact { get; set; } = true;

    public Func<Task>? OnReplace { get; set; }

    public IReadOnlyList<AlarmPlan> Plans
    {
        get
        {
            lock (_plans)
            {
                return _plans.ToList();
            }
        }
    }

    /// <summary>Wie auf dem Geraet: die Aufgaben des zuletzt gesetzten Plans, ohne Plan die vorgegebenen.</summary>
    public IReadOnlyCollection<Guid> ScheduledTaskIds =>
        Plans.Count == 0 ? ScheduledBefore : Last.Reminders.Select(reminder => reminder.TaskId).ToList();

    /// <summary>Was vor dem Ausschalten noch gesetzt war.</summary>
    public IReadOnlyCollection<Guid> ScheduledBefore { get; set; } = [];

    public AlarmPlan Last => Plans[^1];

    public IReadOnlyList<string> LastTitles => Last.Reminders.Select(reminder => reminder.Title).ToList();

    public Task ReplaceAsync(AlarmPlan plan, CancellationToken cancellationToken)
    {
        lock (_plans)
        {
            _plans.Add(plan);
        }

        return OnReplace?.Invoke() ?? Task.CompletedTask;
    }
}
