namespace Huskety.App.Tests.Reminders;

/// <summary>Die Aktion "Erledigt" einer Erinnerungsmeldung (US-501c).</summary>
public sealed class ReminderActionsTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task CompleteAsync_OffeneAufgabe_HaktSieAbUndGleichtAb()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var id = await setup.AddAsync("Anruf", TimeSpan.FromHours(1));
        var settled = 0;

        var done = await setup.Actions.CompleteAsync(id, () => settled++, _none);

        Assert.True(done);
        Assert.Equal(1, settled);
        Assert.True((await setup.Fixture.Tasks.FindAsync(id, _none))!.Completed.Value);
        Assert.Equal(1, setup.Sync.Runs);
    }

    [Fact]
    public async Task CompleteAsync_AbgehakteAufgabe_PlantIhrenAlarmNichtMehr()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var id = await setup.AddAsync("Anruf", TimeSpan.FromHours(1));
        await setup.Alarms.RescheduleAsync(_none);

        await setup.Actions.CompleteAsync(id, () => { }, _none);
        await setup.Alarms.RescheduleAsync(_none);

        Assert.Empty(setup.Scheduler.Last.Reminders);
    }

    [Fact]
    public async Task CompleteAsync_AufgabeInzwischenGeloescht_AendertNichtsUndLaesstDieMeldungVerschwinden()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var id = await setup.AddAsync("Anruf", TimeSpan.FromHours(1));
        await setup.Tasks.DeleteAsync(id, _none);
        var settled = 0;

        var done = await setup.Actions.CompleteAsync(id, () => settled++, _none);

        Assert.False(done);
        Assert.Equal(1, settled);
        Assert.False((await setup.Fixture.Tasks.FindAsync(id, _none))!.Completed.Value);
        Assert.Equal(0, setup.Sync.Runs);
    }

    [Fact]
    public async Task CompleteAsync_UnbekannteAufgabe_LiefertFalsch()
    {
        using var setup = await AlarmSetup.CreateAsync();

        var done = await setup.Actions.CompleteAsync(Guid.NewGuid(), () => { }, _none);

        Assert.False(done);
    }

    [Fact]
    public async Task CompleteAsync_ZeitlimitImAbgleich_BleibtAbgehakt()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var id = await setup.AddAsync("Anruf", TimeSpan.FromHours(1));
        setup.Sync.OnSyncNow = _ => Task.FromCanceled(new CancellationToken(canceled: true));

        var done = await setup.Actions.CompleteAsync(id, () => { }, _none);

        Assert.True(done);
        Assert.True((await setup.Fixture.Tasks.FindAsync(id, _none))!.Completed.Value);
    }
}
