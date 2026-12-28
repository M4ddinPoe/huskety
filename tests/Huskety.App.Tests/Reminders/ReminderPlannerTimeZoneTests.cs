using Huskety.App.Tests.Lists;

namespace Huskety.App.Tests.Reminders;

public sealed class ReminderPlannerTimeZoneTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    private static async Task<(ListFixture Fixture, Guid ListId)> CreateAsync(DateTimeOffset now, TimeZoneInfo zone)
    {
        var fixture = await ListFixture.CreateAsync();
        fixture.Clock.Set(now);
        fixture.Clock.Zone = zone;
        var list = await fixture.Service.CreateAsync("Liste", _none);
        return (fixture, list.Id);
    }

    [Fact]
    public async Task GetUpcomingAsync_LokaleZeit_WirdInDerAktuellenZeitzoneZumZeitpunkt()
    {
        var (fixture, listId) = await CreateAsync(new(2026, 3, 1, 0, 0, 0, TimeSpan.Zero), PlannerSetup.Fixed(5));
        using var _ = fixture;
        await PlannerSetup.AddAsync(fixture, listId, "Neun Uhr", new DateTime(2026, 3, 2, 9, 0, 0));

        var reminder = Assert.Single(await PlannerSetup.Create(fixture).GetUpcomingAsync(_none));

        Assert.Equal(new DateTimeOffset(2026, 3, 2, 4, 0, 0, TimeSpan.Zero), reminder.At);
        Assert.Equal(new DateTime(2026, 3, 2, 9, 0, 0), reminder.LocalAt);
    }

    [Fact]
    public async Task GetUpcomingAsync_ZeitInDerFruehjahrsluecke_GiltDieErsteGueltigeZeitDanach()
    {
        var zone = PlannerSetup.CentralEurope();
        var (fixture, listId) = await CreateAsync(new(2026, 3, 28, 12, 0, 0, TimeSpan.Zero), zone);
        using var _ = fixture;
        await PlannerSetup.AddAsync(fixture, listId, "Luecke", new DateTime(2026, 3, 29, 2, 30, 0));
        await PlannerSetup.AddAsync(fixture, listId, "Danach", new DateTime(2026, 3, 29, 3, 30, 0));

        var result = await PlannerSetup.Create(fixture).GetUpcomingAsync(_none);

        Assert.Equal(new DateTimeOffset(2026, 3, 29, 3, 0, 0, TimeSpan.FromHours(2)), result[0].At);
        Assert.Equal(new DateTimeOffset(2026, 3, 29, 1, 30, 0, TimeSpan.Zero), result[1].At);
        Assert.Equal(new DateTime(2026, 3, 29, 2, 30, 0), result[0].LocalAt);
    }

    [Fact]
    public async Task GetUpcomingAsync_ZeitBeiDerHerbstumstellungDoppelt_GiltDasErsteAuftreten()
    {
        var zone = PlannerSetup.CentralEurope();
        var (fixture, listId) = await CreateAsync(new(2026, 10, 24, 12, 0, 0, TimeSpan.Zero), zone);
        using var _ = fixture;
        await PlannerSetup.AddAsync(fixture, listId, "Doppelt", new DateTime(2026, 10, 25, 2, 30, 0));
        await PlannerSetup.AddAsync(fixture, listId, "Winterzeit", new DateTime(2026, 10, 25, 3, 30, 0));

        var result = await PlannerSetup.Create(fixture).GetUpcomingAsync(_none);

        Assert.Equal(new DateTimeOffset(2026, 10, 25, 0, 30, 0, TimeSpan.Zero), result[0].At);
        Assert.Equal(new DateTimeOffset(2026, 10, 25, 2, 30, 0, TimeSpan.Zero), result[1].At);
    }

    [Fact]
    public async Task GetUpcomingAsync_SommerUndWinterzeit_RechnetMitDemVersatzDesTages()
    {
        var zone = PlannerSetup.CentralEurope();
        var (fixture, listId) = await CreateAsync(new(2026, 3, 20, 0, 0, 0, TimeSpan.Zero), zone);
        using var _ = fixture;
        await PlannerSetup.AddAsync(fixture, listId, "Winter", new DateTime(2026, 3, 28, 9, 0, 0));
        await PlannerSetup.AddAsync(fixture, listId, "Sommer", new DateTime(2026, 3, 30, 9, 0, 0));

        var result = await PlannerSetup.Create(fixture).GetUpcomingAsync(_none);

        Assert.Equal(new DateTimeOffset(2026, 3, 28, 8, 0, 0, TimeSpan.Zero), result[0].At);
        Assert.Equal(new DateTimeOffset(2026, 3, 30, 7, 0, 0, TimeSpan.Zero), result[1].At);
    }

    [Fact]
    public async Task GetUpcomingAsync_ZeitzoneGewechselt_NeunUhrBleibtNeunUhrDerNeuenZone()
    {
        var (fixture, listId) = await CreateAsync(new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero), PlannerSetup.CentralEurope());
        using var _ = fixture;
        await PlannerSetup.AddAsync(fixture, listId, "Neun Uhr", new DateTime(2026, 6, 2, 9, 0, 0));
        var planner = PlannerSetup.Create(fixture);
        var before = Assert.Single(await planner.GetUpcomingAsync(_none));

        fixture.Clock.Zone = PlannerSetup.Fixed(-5);
        var after = Assert.Single(await planner.GetUpcomingAsync(_none));

        Assert.Equal(new DateTimeOffset(2026, 6, 2, 7, 0, 0, TimeSpan.Zero), before.At);
        Assert.Equal(new DateTimeOffset(2026, 6, 2, 14, 0, 0, TimeSpan.Zero), after.At);
        Assert.Equal(before.LocalAt, after.LocalAt);
    }

    [Fact]
    public async Task GetMissedAsync_ZeitzoneGewechselt_ErinnerungWirdErstInDerNeuenZoneFaellig()
    {
        var (fixture, listId) = await CreateAsync(new(2026, 6, 2, 8, 0, 0, TimeSpan.Zero), PlannerSetup.CentralEurope());
        using var _ = fixture;
        await PlannerSetup.AddAsync(fixture, listId, "Neun Uhr", new DateTime(2026, 6, 2, 9, 0, 0));
        var planner = PlannerSetup.Create(fixture);
        var missedInBerlin = await planner.GetMissedAsync(TimeSpan.FromDays(1), _none);

        fixture.Clock.Zone = PlannerSetup.Fixed(-5);
        var missedInNewYork = await planner.GetMissedAsync(TimeSpan.FromDays(1), _none);

        Assert.Single(missedInBerlin);
        Assert.Empty(missedInNewYork);
        Assert.Single(await planner.GetUpcomingAsync(_none));
    }
}
