namespace Huskety.App.Tests.Persistence;

internal sealed class TestClock : TimeProvider
{
    private DateTimeOffset _now = new(2026, 3, 1, 8, 30, 0, 123, TimeSpan.Zero);

    /// <summary>Zeitzone des Geraets fuer <see cref="TimeProvider.GetLocalNow"/>; Standard ist UTC.</summary>
    public TimeZoneInfo Zone { get; set; } = TimeZoneInfo.Utc;

    public override TimeZoneInfo LocalTimeZone => Zone;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan span) => _now += span;

    public void Set(DateTimeOffset now) => _now = now;
}
