namespace Huskety.App.Tests.Today;

/// <summary>Feste Zeit in frei waehlbarer Zeitzone; Zeitgeber laufen nie von selbst.</summary>
internal sealed class ZonedTimeProvider(DateTimeOffset now, TimeZoneInfo zone) : TimeProvider
{
    public List<ManualTimer> Timers { get; } = [];

    public override TimeZoneInfo LocalTimeZone => zone;

    public override DateTimeOffset GetUtcNow() => now;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ManualTimer(callback, state, dueTime);
        Timers.Add(timer);
        return timer;
    }
}
