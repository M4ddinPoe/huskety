namespace Huskety.App.Tests.Reminders;

/// <summary>Nach dem Einschalten des Geraets: verpasste Erinnerungen der letzten 24 Stunden (US-501c).</summary>
public sealed class ReminderAlarmsCatchUpTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task CatchUpAsync_AlarmImAusgeschaltetenZustandVerpasst_MeldetIhnUndPlantNeu()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var missed = await setup.AddAsync("Verpasst", TimeSpan.FromHours(1));
        await setup.AddAsync("Spaeter", TimeSpan.FromHours(30));
        await setup.Alarms.RescheduleAsync(_none);
        setup.Fixture.Clock.Advance(TimeSpan.FromHours(5));

        await setup.Alarms.CatchUpAsync(_none);

        Assert.Equal(missed, Assert.Single(setup.Notifier.Notified).TaskId);
        Assert.Equal(["Spaeter"], setup.Scheduler.LastTitles);
    }

    [Fact]
    public async Task CatchUpAsync_AlarmHatSchonAusgeloest_MeldetIhnNichtNochEinmal()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var id = await setup.AddAsync("Anruf", TimeSpan.FromHours(1));
        await setup.Alarms.RescheduleAsync(_none);
        setup.Fixture.Clock.Advance(TimeSpan.FromHours(1));
        await setup.Alarms.FireAsync(id, _none);
        setup.Fixture.Clock.Advance(TimeSpan.FromHours(2));

        await setup.Alarms.CatchUpAsync(_none);

        Assert.Single(setup.Notifier.Notified);
    }

    [Fact]
    public async Task CatchUpAsync_ErinnerungAelterAls24Stunden_MeldetSieNicht()
    {
        using var setup = await AlarmSetup.CreateAsync();
        await setup.AddAsync("Alt", TimeSpan.FromHours(1));
        await setup.Alarms.RescheduleAsync(_none);
        setup.Fixture.Clock.Advance(TimeSpan.FromHours(25) + TimeSpan.FromMinutes(1));

        await setup.Alarms.CatchUpAsync(_none);

        Assert.Empty(setup.Notifier.Notified);
    }

    [Fact]
    public async Task CatchUpAsync_GenauVor24Stunden_MeldetSieNoch()
    {
        using var setup = await AlarmSetup.CreateAsync();
        await setup.AddAsync("Grenze", TimeSpan.FromHours(1));
        await setup.Alarms.RescheduleAsync(_none);
        setup.Fixture.Clock.Advance(TimeSpan.FromHours(25));

        await setup.Alarms.CatchUpAsync(_none);

        Assert.Single(setup.Notifier.Notified);
    }

    [Fact]
    public async Task CatchUpAsync_EineMeldungScheitert_MeldetDieUebrigenUndPlantTrotzdemNeu()
    {
        using var setup = await AlarmSetup.CreateAsync();
        await setup.AddAsync("Kaputt", TimeSpan.FromHours(1));
        var other = await setup.AddAsync("Heil", TimeSpan.FromHours(2));
        await setup.AddAsync("Spaeter", TimeSpan.FromHours(30));
        await setup.Alarms.RescheduleAsync(_none);
        setup.Notifier.FailingTitles.Add("Kaputt");
        setup.Fixture.Clock.Advance(TimeSpan.FromHours(3));

        await Assert.ThrowsAsync<InvalidOperationException>(() => setup.Alarms.CatchUpAsync(_none));

        Assert.Equal(other, Assert.Single(setup.Notifier.Notified).TaskId);
        Assert.Equal(["Spaeter"], setup.Scheduler.LastTitles);
    }

    [Fact]
    public async Task FireAsync_MeldungScheitert_PlantTrotzdemNeu()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var id = await setup.AddAsync("Kaputt", TimeSpan.FromHours(1));
        await setup.AddAsync("Spaeter", TimeSpan.FromHours(4));
        setup.Notifier.FailingTitles.Add("Kaputt");
        setup.Fixture.Clock.Advance(TimeSpan.FromHours(1));

        await Assert.ThrowsAsync<InvalidOperationException>(() => setup.Alarms.FireAsync(id, _none));

        Assert.Equal(["Spaeter"], setup.Scheduler.LastTitles);
    }

    [Fact]
    public async Task CatchUpAsync_InzwischenErledigt_MeldetNichts()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var id = await setup.AddAsync("Anruf", TimeSpan.FromHours(1));
        setup.Scheduler.ScheduledBefore = [id];
        await setup.Tasks.SetCompletedAsync(id, true, _none);
        setup.Fixture.Clock.Advance(TimeSpan.FromHours(2));

        await setup.Alarms.CatchUpAsync(_none);

        Assert.Empty(setup.Notifier.Notified);
    }
}
