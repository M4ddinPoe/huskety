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
