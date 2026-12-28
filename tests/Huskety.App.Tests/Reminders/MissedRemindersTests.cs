using Huskety.App.Application.Reminders;

namespace Huskety.App.Tests.Reminders;

/// <summary>US-502b: Welche Erinnerungen der Desktop beim Start als verpasst zeigt.</summary>
public sealed class MissedRemindersTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    private static IReadOnlyList<string> Titles(IReadOnlyList<MissedReminderDto> missed) =>
        missed.Select(reminder => reminder.Notice.Title).ToList();

    [Fact]
    public async Task FindAsync_ErinnerungVorDemStart_LiefertSieMitListe()
    {
        using var setup = await LoopSetup.CreateAsync();
        var id = await setup.AddAsync("Anruf", TimeSpan.FromHours(-1));

        var missed = await setup.NewMissed().FindAsync(_none);

        var reminder = Assert.Single(missed);
        Assert.Equal(id, reminder.Notice.TaskId);
        Assert.Equal(setup.ListId, reminder.Notice.ListId);
        Assert.Equal("Liste", reminder.Notice.ListName);
    }

    [Fact]
    public async Task FindAsync_MehrereVerpasst_LiefertSieNachZeit()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Spaeter", TimeSpan.FromHours(-1));
        await setup.AddAsync("Frueher", TimeSpan.FromDays(-2));

        var missed = await setup.NewMissed().FindAsync(_none);

        Assert.Equal(["Frueher", "Spaeter"], Titles(missed));
    }

    [Fact]
    public async Task FindAsync_GenauSiebenTageVorDemStart_LiefertSie()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Grenze", -MissedReminderWindows.Desktop);

        var missed = await setup.NewMissed().FindAsync(_none);

        Assert.Equal(["Grenze"], Titles(missed));
    }

    [Fact]
    public async Task FindAsync_AelterAlsSiebenTage_UebergehtSieStill()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Alt", -MissedReminderWindows.Desktop - TimeSpan.FromMinutes(1));

        var missed = await setup.NewMissed().FindAsync(_none);

        Assert.Empty(missed);
    }

    [Fact]
    public async Task FindAsync_ErinnerungAbDemStart_LiefertSieNicht()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Jetzt", TimeSpan.Zero);
        await setup.AddAsync("Gleich", TimeSpan.FromMinutes(1));
        setup.Advance(TimeSpan.FromMinutes(2));

        var missed = await setup.NewMissed().FindAsync(_none);

        Assert.Empty(missed);
    }

    [Fact]
    public async Task FindAsync_SchonGemeldet_LiefertSieNicht()
    {
        using var setup = await LoopSetup.CreateAsync();
        var id = await setup.AddAsync("Gesehen", TimeSpan.FromHours(-1));
        await setup.Store.AddAsync([new ShownReminder(id, LoopSetup.StartedAt.DateTime.AddHours(-1))], LoopSetup.StartedAt, _none);

        var missed = await setup.NewMissed().FindAsync(_none);

        Assert.Empty(missed);
    }

    [Fact]
    public async Task FindAsync_AufgabeErledigt_LiefertSieNicht()
    {
        using var setup = await LoopSetup.CreateAsync();
        var id = await setup.AddAsync("Erledigt", TimeSpan.FromHours(-1));
        await setup.Fixture.TaskService.SetCompletedAsync(id, true, _none);

        var missed = await setup.NewMissed().FindAsync(_none);

        Assert.Empty(missed);
    }

    [Fact]
    public async Task FindAsync_AufgabeImPapierkorb_LiefertSieNicht()
    {
        using var setup = await LoopSetup.CreateAsync();
        var id = await setup.AddAsync("Geloescht", TimeSpan.FromHours(-1));
        await setup.Fixture.TaskService.DeleteAsync(id, _none);

        var missed = await setup.NewMissed().FindAsync(_none);

        Assert.Empty(missed);
    }

    [Fact]
    public async Task MarkShownAsync_NaechsterStart_LiefertSieNichtMehr()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Anruf", TimeSpan.FromHours(-1));
        var first = setup.NewMissed();
        await first.MarkShownAsync(await first.FindAsync(_none), _none);

        var again = await setup.NewMissed().FindAsync(_none);

        Assert.Empty(again);
    }

    [Fact]
    public async Task FindAsync_SchleifeHatGeprueft_LiefertSieTrotzdemUndSchleifeMeldetSieNicht()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Anruf", TimeSpan.FromHours(-1));

        await setup.Loop.CheckAsync(_none);

        Assert.Empty(setup.Notifier.Notified);
        Assert.Equal(["Anruf"], Titles(await setup.NewMissed().FindAsync(_none)));
    }
}
