namespace Huskety.Server.Tests;

/// <summary>Uhr fuer Tests: Jede Wartezeit vergeht sofort, die Zeit springt dabei weiter.</summary>
internal sealed class SkippingTimeProvider(Action? onDelay = null) : TimeProvider
{
    private DateTimeOffset _now = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

    public int Delays { get; private set; }

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan duration) => _now += duration;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        Delays++;
        Advance(dueTime);
        onDelay?.Invoke();
        return new Timer(callback, state, TimeSpan.Zero, Timeout.InfiniteTimeSpan);
    }
}
