using Huskety.App.Application.Reminders;

namespace Huskety.App.Tests.Reminders;

/// <summary>US-502a: Die Schleife prueft beim Start und jede Minute; Fehler beim Melden verlieren keine Erinnerung.</summary>
public sealed class DesktopReminderLoopTimerTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task Start_PrueftSofortUndDanachJedeMinute()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Sofort", TimeSpan.Zero);
        await setup.AddAsync("Gleich", TimeSpan.FromMinutes(1));

        setup.Loop.Start();
        await setup.Loop.Background;
        var atStart = setup.NotifiedTitles();
        setup.Advance(DesktopReminderLoop.CheckEvery);
        var timer = Assert.Single(setup.Clock.Timers);
        timer.Fire();
        await setup.Loop.Background;

        Assert.Equal(["Sofort"], atStart);
        Assert.Equal(["Sofort", "Gleich"], setup.NotifiedTitles());
        Assert.Equal((TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1)), (timer.DueTime, timer.Period));
    }

    [Fact]
    public async Task Start_ZweimalAufgerufen_LegtNurEinenZeitgeberAn()
    {
        using var setup = await LoopSetup.CreateAsync();

        setup.Loop.Start();
        setup.Loop.Start();
        await setup.Loop.Background;

        Assert.Single(setup.Clock.Timers);
    }

    [Fact]
    public async Task Dispose_GibtDenZeitgeberFreiUndPrueftNichtMehr()
    {
        using var setup = await LoopSetup.CreateAsync();
        setup.Loop.Start();
        await setup.Loop.Background;
        await setup.AddAsync("Danach", TimeSpan.FromMinutes(1));
        setup.Advance(TimeSpan.FromMinutes(1));

        setup.Loop.Dispose();
        setup.Clock.Timers[0].Fire();
        await setup.Loop.Background;

        Assert.True(setup.Clock.Timers[0].IsDisposed);
        Assert.Empty(setup.Notifier.Notified);
    }

    [Fact]
    public async Task CheckAsync_EineMeldungScheitert_MerktNurDieGemeldetenUndVersuchtDenRestErneut()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Abgelehnt", TimeSpan.FromMinutes(1));
        await setup.AddAsync("Gemeldet", TimeSpan.FromMinutes(1));
        setup.Advance(TimeSpan.FromMinutes(1));
        setup.Notifier.FailingTitles.Add("Abgelehnt");

        await Assert.ThrowsAsync<InvalidOperationException>(() => setup.Loop.CheckAsync(_none));
        setup.Notifier.FailingTitles.Clear();
        setup.Advance(DesktopReminderLoop.CheckEvery);
        await setup.Loop.CheckAsync(_none);

        Assert.Equal(["Gemeldet", "Abgelehnt"], setup.NotifiedTitles());
    }

    [Fact]
    public async Task Start_MeldungScheitert_LaeuftBeiDerNaechstenPruefungWeiter()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Anruf", TimeSpan.Zero);
        setup.Notifier.FailingTitles.Add("Anruf");

        setup.Loop.Start();
        await setup.Loop.Background;
        setup.Notifier.FailingTitles.Clear();
        setup.Clock.Timers[0].Fire();
        await setup.Loop.Background;

        Assert.Equal(["Anruf"], setup.NotifiedTitles());
    }

    [Fact]
    public async Task CheckAsync_UhrVorDemStart_MeldetNichts()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Frueher", TimeSpan.FromMinutes(-30));
        setup.Advance(TimeSpan.FromHours(-1));

        await setup.Loop.CheckAsync(_none);

        Assert.Empty(setup.Notifier.Notified);
    }

    [Fact]
    public async Task CheckAsync_GemerktVorMehrAls30Tagen_RaeumtDenEintragAuf()
    {
        using var setup = await LoopSetup.CreateAsync();
        var old = new ShownReminder(Guid.CreateVersion7(), LoopSetup.StartedAt.DateTime);
        await setup.Store.AddAsync([old], LoopSetup.StartedAt, _none);
        setup.Advance(DesktopReminderLoop.KeepShownFor + TimeSpan.FromMinutes(1));

        await setup.Loop.CheckAsync(_none);

        Assert.Empty(await setup.Store.FindAsync([old], _none));
    }

    [Fact]
    public async Task CheckAsync_AppLaeuftLaengerAls30Tage_MeldetAltesNichtErneut()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("Anruf", TimeSpan.FromMinutes(1));
        setup.Advance(TimeSpan.FromMinutes(1));
        await setup.Loop.CheckAsync(_none);

        setup.Advance(DesktopReminderLoop.KeepShownFor + TimeSpan.FromMinutes(1));
        await setup.Loop.CheckAsync(_none);

        Assert.Single(setup.Notifier.Notified);
    }
}
