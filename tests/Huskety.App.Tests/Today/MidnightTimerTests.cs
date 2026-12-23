using Huskety.App.ViewModels.Today;

namespace Huskety.App.Tests.Today;

public sealed class MidnightTimerTests
{
    /// <summary>Wie Sao Paulo 2018: Die Sommerzeit beginnt am 4. November um 00:00, die lokale Mitternacht gibt es dann nicht.</summary>
    private static TimeZoneInfo CreateZoneWithMidnightGap()
    {
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            new DateTime(2018, 1, 1),
            new DateTime(2018, 12, 31),
            TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 0, 0, 0), 11, 4),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 0, 0, 0), 2, 17));
        return TimeZoneInfo.CreateCustomTimeZone("Test/MidnightGap", TimeSpan.FromHours(-3), "Test", "Test", "Test", [rule]);
    }

    [Fact]
    public void Restart_MitternachtFaelltInDieSommerzeitLuecke_PlantAufDieErsteGueltigeZeit()
    {
        var zone = CreateZoneWithMidnightGap();
        var now = new DateTimeOffset(2018, 11, 3, 12, 0, 0, TimeSpan.FromHours(-3));
        var time = new ZonedTimeProvider(now, zone);
        using var timer = new MidnightTimer(time, () => { });

        timer.Restart();

        Assert.Equal(TimeSpan.FromHours(12), Assert.Single(time.Timers).DueTime);
    }

    /// <summary>Die Sommerzeit endet am 1. Maerz um 01:00 und springt auf 00:00 zurueck, die Mitternacht gibt es doppelt.</summary>
    private static TimeZoneInfo CreateZoneWithDoubleMidnight()
    {
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            new DateTime(2018, 1, 1),
            new DateTime(2018, 12, 31),
            TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 3, 0, 0), 1, 2),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 1, 0, 0), 3, 1));
        return TimeZoneInfo.CreateCustomTimeZone("Test/DoubleMidnight", TimeSpan.FromHours(-3), "Test", "Test", "Test", [rule]);
    }

    [Fact]
    public void Restart_MitternachtKommtDoppelt_PlantAufDasErsteAuftreten()
    {
        var zone = CreateZoneWithDoubleMidnight();
        var now = new DateTimeOffset(2018, 2, 28, 12, 0, 0, TimeSpan.FromHours(-2));
        var time = new ZonedTimeProvider(now, zone);
        using var timer = new MidnightTimer(time, () => { });

        timer.Restart();

        Assert.Equal(TimeSpan.FromHours(12), Assert.Single(time.Timers).DueTime);
    }

    [Fact]
    public void Fire_CallbackWirftAusnahme_PlantDenNaechstenTrotzdem()
    {
        var now = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);
        var time = new ZonedTimeProvider(now, TimeZoneInfo.Utc);
        using var timer = new MidnightTimer(time, () => throw new InvalidOperationException());
        timer.Restart();

        Assert.Throws<InvalidOperationException>(() => time.Timers[0].Fire());

        Assert.Equal(2, time.Timers.Count);
    }

    [Fact]
    public void Restart_MitternachtIstNurWenigeMillisekundenEntfernt_WartetMindestensEineSekunde()
    {
        var now = new DateTimeOffset(2026, 3, 1, 23, 59, 59, 500, TimeSpan.Zero);
        var time = new ZonedTimeProvider(now, TimeZoneInfo.Utc);
        using var timer = new MidnightTimer(time, () => { });

        timer.Restart();

        Assert.Equal(TimeSpan.FromSeconds(1), Assert.Single(time.Timers).DueTime);
    }
}
