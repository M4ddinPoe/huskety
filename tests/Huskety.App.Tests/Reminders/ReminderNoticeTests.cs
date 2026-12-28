namespace Huskety.App.Tests.Reminders;

public sealed class ReminderNoticeTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task FireAsync_ErinnerungFaellig_MeldetTitelUndListe()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var id = await setup.AddAsync("Anruf", TimeSpan.FromHours(1));
        setup.Fixture.Clock.Advance(TimeSpan.FromHours(1));

        await setup.Alarms.FireAsync(id, _none);

        var notice = Assert.Single(setup.Notifier.Notified);
        Assert.Equal(("Anruf", "Liste", setup.ListId, false), (notice.Title, notice.ListName, notice.ListId, notice.IsInbox));
    }

    [Fact]
    public async Task FireAsync_AufgabeImEingang_KennzeichnetDenEingang()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var inbox = (await setup.Lists.GetListsAsync(_none)).Single(list => list.IsInbox);
        var task = await setup.Tasks.AddAsync(inbox.Id, "Anruf", _none);
        await setup.SetReminderAsync(task.Id, TimeSpan.FromHours(1));
        setup.Fixture.Clock.Advance(TimeSpan.FromHours(1));

        await setup.Alarms.FireAsync(task.Id, _none);

        var notice = Assert.Single(setup.Notifier.Notified);
        Assert.True(notice.IsInbox);
        Assert.Equal(inbox.Id, notice.ListId);
    }

    [Fact]
    public async Task FireAsync_ListeUmbenannt_MeldetDenNeuenNamen()
    {
        using var setup = await AlarmSetup.CreateAsync();
        var id = await setup.AddAsync("Anruf", TimeSpan.FromHours(1));
        var list = (await setup.Lists.GetListsAsync(_none)).Single(item => item.Id == setup.ListId);
        await setup.Lists.UpdateAsync(setup.ListId, "Arbeit", list.Color, list.Icon, _none);
        setup.Fixture.Clock.Advance(TimeSpan.FromHours(1));

        await setup.Alarms.FireAsync(id, _none);

        Assert.Equal("Arbeit", Assert.Single(setup.Notifier.Notified).ListName);
    }
}
