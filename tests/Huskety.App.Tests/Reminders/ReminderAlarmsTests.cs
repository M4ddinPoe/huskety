using Huskety.App.Application.Reminders;
using Huskety.App.Application.Sync;

namespace Huskety.App.Tests.Reminders;

public sealed class ReminderAlarmsTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task RescheduleAsync_OffeneErinnerungen_SetztJeErinnerungEinenAlarmUndEinenZumNeuplanen()
    {
        using var setup = await AlarmSetup.CreateAsync();
        await setup.AddAsync("Spaeter", TimeSpan.FromHours(5));
        await setup.AddAsync("Bald", TimeSpan.FromHours(1));

        await setup.Alarms.RescheduleAsync(_none);

        Assert.Equal(["Bald", "Spaeter"], setup.Scheduler.LastTitles);
        Assert.Equal(AlarmSetup.Now + ReminderAlarms.ReplanEvery, setup.Scheduler.Last.ReplanAt);
    }

    [Fact]
    public async Task RescheduleAsync_ErledigtGeloeschtOderVerschoben_VerliertDenAltenAlarm()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var done = await setup.AddAsync("Erledigt", TimeSpan.FromHours(1));
        var deleted = await setup.AddAsync("Geloescht", TimeSpan.FromHours(1));
        var moved = await setup.AddAsync("Verschoben", TimeSpan.FromHours(1));
        var cleared = await setup.AddAsync("Ohne Erinnerung", TimeSpan.FromHours(1));
        await setup.Alarms.RescheduleAsync(_none);

        await setup.Tasks.SetCompletedAsync(done, true, _none);
        await setup.Tasks.DeleteAsync(deleted, _none);
        await setup.SetReminderAsync(moved, TimeSpan.FromHours(3));
        await setup.Reminders.SetAsync(cleared, null, _none);
        await setup.Alarms.RescheduleAsync(_none);

        var only = Assert.Single(setup.Scheduler.Last.Reminders);
        Assert.Equal(moved, only.TaskId);
        Assert.Equal(AlarmSetup.Now.AddHours(3), only.At);
    }

    [Fact]
    public async Task Start_Aufgerufen_PlantSofortUndNurEinmal()
    {
        using var setup = await AlarmSetup.CreateAsync();
        await setup.AddAsync("Anruf", TimeSpan.FromHours(1));

        setup.Alarms.Start();
        await setup.Alarms.Background;
        setup.Alarms.Start();
        await setup.Alarms.Background;

        Assert.Equal(["Anruf"], Assert.Single(setup.Scheduler.Plans).Reminders.Select(reminder => reminder.Title));
    }

    [Fact]
    public async Task Start_DanachLokaleDatenaenderung_PlantNachJederAenderungNeu()
    {
        using var setup = await AlarmSetup.CreateAsync();
        setup.Alarms.Start();
        await setup.Alarms.Background;

        var id = await setup.AddAsync("Neu", TimeSpan.FromHours(2));
        await setup.Alarms.Background;
        var afterReminder = setup.Scheduler.LastTitles;
        await setup.Tasks.SetCompletedAsync(id, true, _none);
        await setup.Alarms.Background;

        Assert.Equal(["Neu"], afterReminder);
        Assert.Empty(setup.Scheduler.Last.Reminders);
    }

    [Fact]
    public async Task Start_ListeGeloescht_VerliertDieAlarmeIhrerAufgaben()
    {
        using var setup = await AlarmSetup.CreateAsync();
        await setup.AddAsync("In der Liste", TimeSpan.FromHours(2));
        setup.Alarms.Start();
        await setup.Alarms.Background;

        await setup.Lists.DeleteAsync(setup.ListId, _none);
        await setup.Alarms.Background;

        Assert.Empty(setup.Scheduler.Last.Reminders);
    }

    [Fact]
    public async Task Start_AbgleichUebernimmtAenderungen_PlantNeu()
    {
        using var setup = await AlarmSetup.CreateAsync();
        setup.Alarms.Start();
        await setup.Alarms.Background;
        // Der Abgleich schreibt an den Use Cases vorbei direkt in die Datenbank.
        var remote = await setup.Fixture.AddTaskAsync(setup.ListId);
        await setup.Fixture.Tasks.SaveAsync(remote.SetReminder(AlarmSetup.Now.DateTime.AddHours(4), AlarmSetup.Now), _none);

        setup.Sync.ApplyRemote();
        await setup.Alarms.Background;

        Assert.Equal(remote.Id, Assert.Single(setup.Scheduler.Last.Reminders).TaskId);
    }

    [Fact]
    public async Task Start_AbgelehnteAenderungVerworfen_PlantNeu()
    {
        using var setup = await AlarmSetup.CreateAsync();
        setup.Alarms.Start();
        await setup.Alarms.Background;

        setup.Sync.Discard(new SyncRejection("task", Guid.NewGuid(), "reminderAt", "purged"));
        await setup.Alarms.Background;

        Assert.Equal(2, setup.Scheduler.Plans.Count);
    }

    [Fact]
    public async Task Dispose_DanachDatenaenderung_PlantNichtMehr()
    {
        using var setup = await AlarmSetup.CreateAsync();
        setup.Alarms.Start();
        await setup.Alarms.Background;
        setup.Alarms.Dispose();

        await setup.AddAsync("Nach dem Ende", TimeSpan.FromHours(1));
        setup.Sync.ApplyRemote();

        Assert.Single(setup.Scheduler.Plans);
    }

    [Fact]
    public async Task ExactAlarmsAllowed_BerechtigungFehlt_IstFalsch()
    {
        using var setup = await AlarmSetup.CreateAsync();
        setup.Scheduler.CanScheduleExact = false;

        Assert.False(setup.Alarms.ExactAlarmsAllowed);
    }
}
