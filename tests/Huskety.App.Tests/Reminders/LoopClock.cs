using Huskety.App.Tests.Persistence;
using Huskety.App.Tests.Today;

namespace Huskety.App.Tests.Reminders;

/// <summary>Zeit und Zeitzone aus <see cref="TestClock"/>; Zeitgeber laufen nie von selbst, <see cref="ManualTimer.Fire"/> loest sie aus.</summary>
internal sealed class LoopClock(TestClock clock) : TimeProvider
{
    public List<ManualTimer> Timers { get; } = [];

    public override TimeZoneInfo LocalTimeZone => clock.LocalTimeZone;

    public override DateTimeOffset GetUtcNow() => clock.GetUtcNow();

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ManualTimer(callback, state, dueTime) { Period = period };
        Timers.Add(timer);
        return timer;
    }
}
