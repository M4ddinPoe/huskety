using Huskety.Server.Application.Reminders;

namespace Huskety.Server.Tests;

public sealed class ReminderScheduleTests
{
    private static readonly TimeZoneInfo _berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");

    private static readonly DateTimeOffset _now = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void DueAt_Winterzeit_RechnetMitDerZeitzoneDesKontos()
    {
        var due = ReminderSchedule.DueAt(new DateTime(2026, 12, 24, 9, 0, 0, DateTimeKind.Unspecified), _berlin);

        Assert.Equal(new DateTimeOffset(2026, 12, 24, 8, 0, 0, TimeSpan.Zero), due);
    }

    [Fact]
    public void DueAt_InDerLueckeDerSommerzeit_GiltDasEndeDerLuecke()
    {
        var due = ReminderSchedule.DueAt(new DateTime(2026, 3, 29, 2, 30, 0, DateTimeKind.Unspecified), _berlin);

        Assert.Equal(new DateTimeOffset(2026, 3, 29, 1, 0, 0, TimeSpan.Zero), due);
    }

    [Fact]
    public void DueAt_DoppelteStundeBeimEndeDerSommerzeit_GiltDieErste()
    {
        var due = ReminderSchedule.DueAt(new DateTime(2026, 10, 25, 2, 30, 0, DateTimeKind.Unspecified), _berlin);

        Assert.Equal(new DateTimeOffset(2026, 10, 25, 0, 30, 0, TimeSpan.Zero), due);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(-60, true)]
    [InlineData(-61, false)]
    [InlineData(1, false)]
    public void IsDue_AbstandZuJetzt_HoechstensEineStundeAlt(int minutes, bool expected) =>
        Assert.Equal(expected, ReminderSchedule.IsDue(_now.AddMinutes(minutes), _now));

    [Theory]
    [InlineData("Pacific/Kiritimati")]
    [InlineData("Etc/GMT+12")]
    [InlineData("Europe/Berlin")]
    public void LocalWindow_JedeZeitzone_EnthaeltAlleFaelligenErinnerungen(string zoneId)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        var (earliest, latest) = ReminderSchedule.LocalWindow(_now);

        var newest = TimeZoneInfo.ConvertTime(_now, zone).DateTime;
        var oldest = TimeZoneInfo.ConvertTime(_now - ReminderSchedule.MaxAge, zone).DateTime;

        Assert.InRange(newest, earliest, latest);
        Assert.InRange(oldest, earliest, latest);
    }

    [Fact]
    public void RetryDelays_DreiWeitereVersuche_LiegenInnerhalbVonZehnMinuten()
    {
        var lastRetry = ReminderSchedule.RetryDelays.Take(3).Aggregate(TimeSpan.Zero, (sum, delay) => sum + delay);

        Assert.Equal(4, ReminderSchedule.RetryDelays.Count);
        Assert.True(lastRetry <= TimeSpan.FromMinutes(10));
        Assert.All(ReminderSchedule.RetryDelays, delay => Assert.True(delay > TimeSpan.FromSeconds(60)));
    }
}
