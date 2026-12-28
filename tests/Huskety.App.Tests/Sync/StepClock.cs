using System.Threading.Channels;
using Huskety.App.Tests.Today;

namespace Huskety.App.Tests.Sync;

/// <summary>Zeitgeber laufen nie von selbst: Der Test holt jeden neu angelegten mit <see cref="NextTimerAsync"/> und loest ihn aus.</summary>
internal sealed class StepClock : TimeProvider
{
    private readonly Channel<ManualTimer> _timers = Channel.CreateUnbounded<ManualTimer>();

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ManualTimer(callback, state, dueTime);
        _timers.Writer.TryWrite(timer);
        return timer;
    }

    public async Task<ManualTimer> NextTimerAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        return await _timers.Reader.ReadAsync(timeout.Token);
    }

    public bool HasPendingTimer => _timers.Reader.TryPeek(out _);
}
