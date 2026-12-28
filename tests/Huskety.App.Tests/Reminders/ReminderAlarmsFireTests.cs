using Huskety.App.Application.Reminders;

namespace Huskety.App.Tests.Reminders;

public sealed class ReminderAlarmsFireTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task FireAsync_ErinnerungFaellig_MeldetSieUndPlantOhneSieNeu()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var id = await setup.AddAsync("Anruf", TimeSpan.FromHours(1));
        await setup.AddAsync("Spaeter", TimeSpan.FromHours(4));
        setup.Fixture.Clock.Advance(TimeSpan.FromHours(1));

        await setup.Alarms.FireAsync(id, _none);

        Assert.Equal(id, Assert.Single(setup.Notifier.Notified).TaskId);
        Assert.Equal(["Spaeter"], setup.Scheduler.LastTitles);
    }

    [Fact]
    public async Task FireAsync_AufgabeInzwischenErledigt_MeldetNichts()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var id = await setup.AddAsync("Anruf", TimeSpan.FromHours(1));
        await setup.Tasks.SetCompletedAsync(id, true, _none);
        setup.Fixture.Clock.Advance(TimeSpan.FromHours(1));

        await setup.Alarms.FireAsync(id, _none);

        Assert.Empty(setup.Notifier.Notified);
    }

    [Fact]
    public async Task FireAsync_ErinnerungInzwischenVerschoben_MeldetNichtsUndSetztDenNeuenAlarm()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var id = await setup.AddAsync("Anruf", TimeSpan.FromHours(1));
        await setup.SetReminderAsync(id, TimeSpan.FromHours(3));
        setup.Fixture.Clock.Advance(TimeSpan.FromHours(1));

        await setup.Alarms.FireAsync(id, _none);

        Assert.Empty(setup.Notifier.Notified);
        Assert.Equal(AlarmSetup.Now.AddHours(3), Assert.Single(setup.Scheduler.Last.Reminders).At);
    }

    [Fact]
    public async Task FireAsync_UnbekannteAufgabe_MeldetNichtsUndPlantNeu()
    {
        using var setup = await AlarmSetup.CreateAsync();

        await setup.Alarms.FireAsync(Guid.NewGuid(), _none);

        Assert.Empty(setup.Notifier.Notified);
        Assert.Single(setup.Scheduler.Plans);
    }

    [Fact]
    public async Task RescheduleAsync_MehrErinnerungenAlsAlarme_SetztDieNaechstenUndPlantMitDemLetztenNeu()
    {
        using var setup = await AlarmSetup.CreateAsync();
        for (var minute = 1; minute <= ReminderAlarms.MaxAlarms + 1; minute++)
        {
            await setup.AddAsync($"Aufgabe {minute}", TimeSpan.FromMinutes(minute));
        }

        await setup.Alarms.RescheduleAsync(_none);

        var plan = setup.Scheduler.Last;
        Assert.Equal(ReminderAlarms.MaxAlarms, plan.Reminders.Count);
        Assert.Equal(AlarmSetup.Now.AddMinutes(ReminderAlarms.MaxAlarms), plan.ReplanAt);
    }

    [Fact]
    public async Task RescheduleAsync_WaehrendEinesLaufsZweimalAngestossen_PlantDanachGenauNochEinmalMitNeuemStand()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var release = new TaskCompletionSource();
        var entered = new TaskCompletionSource();
        setup.Scheduler.OnReplace = () =>
        {
            setup.Scheduler.OnReplace = null;
            entered.SetResult();
            return release.Task;
        };
        var first = setup.Alarms.RescheduleAsync(_none);
        await entered.Task;

        await setup.Fixture.Tasks.SaveAsync(
            (await setup.Fixture.AddTaskAsync(setup.ListId)).SetReminder(AlarmSetup.Now.DateTime.AddHours(1), AlarmSetup.Now), _none);
        var second = setup.Alarms.RescheduleAsync(_none);
        var third = setup.Alarms.RescheduleAsync(_none);
        release.SetResult();
        await Task.WhenAll(first, second, third);

        Assert.Equal(2, setup.Scheduler.Plans.Count);
        Assert.Single(setup.Scheduler.Last.Reminders);
    }
}
