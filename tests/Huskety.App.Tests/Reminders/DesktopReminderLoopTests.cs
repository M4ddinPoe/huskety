using Huskety.App.Application.Reminders;

namespace Huskety.App.Tests.Reminders;

/// <summary>US-502a: Welche Erinnerungen der Desktop meldet, und dass jede je Geraet nur einmal kommt.</summary>
public sealed class DesktopReminderLoopTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task CheckAsync_ErinnerungNachDemStartFaellig_MeldetSie()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Anruf", TimeSpan.FromMinutes(5));
        setup.Advance(TimeSpan.FromMinutes(5));

        await setup.Loop.CheckAsync(_none);

        Assert.Equal(["Anruf"], setup.NotifiedTitles());
    }

    [Fact]
    public async Task CheckAsync_ErinnerungNochNichtFaellig_MeldetNichts()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Anruf", TimeSpan.FromMinutes(5));
        setup.Advance(TimeSpan.FromMinutes(4));

        await setup.Loop.CheckAsync(_none);

        Assert.Empty(setup.Notifier.Notified);
    }

    [Fact]
    public async Task CheckAsync_ErinnerungVorDemStart_MeldetNichts()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Verpasst", TimeSpan.FromMinutes(-1));

        await setup.Loop.CheckAsync(_none);

        Assert.Empty(setup.Notifier.Notified);
    }

    [Fact]
    public async Task CheckAsync_ErinnerungGenauZumStart_MeldetSie()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Jetzt", TimeSpan.Zero);

        await setup.Loop.CheckAsync(_none);

        Assert.Equal(["Jetzt"], setup.NotifiedTitles());
    }

    [Fact]
    public async Task CheckAsync_NachRuhezustand_MeldetAllesSeitherFaelligeNachZeit()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Spaeter", TimeSpan.FromHours(2));
        await setup.AddAsync("Frueher", TimeSpan.FromHours(1));
        setup.Advance(TimeSpan.FromHours(3));

        await setup.Loop.CheckAsync(_none);

        Assert.Equal(["Frueher", "Spaeter"], setup.NotifiedTitles());
    }

    [Fact]
    public async Task CheckAsync_ZweitePruefung_MeldetNichtErneut()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Anruf", TimeSpan.FromMinutes(1));
        setup.Advance(TimeSpan.FromMinutes(1));
        await setup.Loop.CheckAsync(_none);
        setup.Advance(DesktopReminderLoop.CheckEvery);

        await setup.Loop.CheckAsync(_none);

        Assert.Single(setup.Notifier.Notified);
    }

    [Fact]
    public async Task CheckAsync_NeueSchleifeNachNeuaufbau_MeldetNichtErneut()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Anruf", TimeSpan.FromMinutes(1));
        setup.Advance(TimeSpan.FromMinutes(1));
        await setup.Loop.CheckAsync(_none);

        await setup.NewLoop().CheckAsync(_none);

        Assert.Single(setup.Notifier.Notified);
    }

    [Fact]
    public async Task CheckAsync_ErinnerungVerschoben_MeldetSieErneut()
    {
        using var setup = await LoopSetup.CreateAsync();
        var id = await setup.AddAsync("Anruf", TimeSpan.FromMinutes(1));
        setup.Advance(TimeSpan.FromMinutes(1));
        await setup.Loop.CheckAsync(_none);
        await setup.SetReminderAsync(id, TimeSpan.FromMinutes(10));
        setup.Advance(TimeSpan.FromMinutes(9));

        await setup.Loop.CheckAsync(_none);

        Assert.Equal(["Anruf", "Anruf"], setup.NotifiedTitles());
    }

    [Fact]
    public async Task CheckAsync_ZeitzoneGewechselt_MeldetNichtErneut()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Anruf", TimeSpan.FromMinutes(1));
        setup.Advance(TimeSpan.FromHours(1));
        await setup.Loop.CheckAsync(_none);

        // Westlich von UTC liegt dieselbe Wanduhrzeit spaeter, also wieder im geprueften Zeitraum.
        setup.Fixture.Clock.Zone = PlannerSetup.Fixed(-1);
        setup.Advance(TimeSpan.FromMinutes(5));
        await setup.Loop.CheckAsync(_none);

        Assert.Single(setup.Notifier.Notified);
    }

    [Fact]
    public async Task CheckAsync_AufgabeErledigt_MeldetNichts()
    {
        using var setup = await LoopSetup.CreateAsync();
        var id = await setup.AddAsync("Anruf", TimeSpan.FromMinutes(1));
        await setup.Fixture.TaskService.SetCompletedAsync(id, true, _none);
        setup.Advance(TimeSpan.FromMinutes(1));

        await setup.Loop.CheckAsync(_none);

        Assert.Empty(setup.Notifier.Notified);
    }

    [Fact]
    public async Task CheckAsync_GemeldeteErinnerung_MerktSieAufDemGeraet()
    {
        using var setup = await LoopSetup.CreateAsync();
        var id = await setup.AddAsync("Anruf", TimeSpan.FromMinutes(1));
        setup.Advance(TimeSpan.FromMinutes(1));

        await setup.Loop.CheckAsync(_none);

        var key = new ShownReminder(id, LoopSetup.StartedAt.DateTime.AddMinutes(1));
        Assert.Contains(key, await setup.Store.FindAsync([key], _none));
    }
}
