using Huskety.App.Application.Reminders;
using Huskety.App.Tests.Lists;

namespace Huskety.App.Tests.Reminders;

public sealed class ReminderPlannerTests
{
    private static readonly CancellationToken _none = CancellationToken.None;
    private static readonly DateTimeOffset _now = new(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

    private static async Task<(ListFixture Fixture, Guid ListId)> CreateAsync()
    {
        var fixture = await ListFixture.CreateAsync();
        fixture.Clock.Set(_now);
        var list = await fixture.Service.CreateAsync("Liste", _none);
        return (fixture, list.Id);
    }

    [Fact]
    public async Task GetUpcomingAsync_ErinnerungenInUndAusserhalbVon30Tagen_LiefertNurDieNaechsten30TageSortiert()
    {
        var (fixture, listId) = await CreateAsync();
        using var _ = fixture;
        await PlannerSetup.AddAsync(fixture, listId, "Spaeter", _now.DateTime.AddDays(30));
        await PlannerSetup.AddAsync(fixture, listId, "Bald", _now.DateTime.AddHours(1));
        await PlannerSetup.AddAsync(fixture, listId, "Zu weit", _now.DateTime.AddDays(30).AddMinutes(1));
        await PlannerSetup.AddAsync(fixture, listId, "Vorbei", _now.DateTime.AddHours(-1));
        await fixture.TaskService.AddAsync(listId, "Ohne", _none);

        var result = await PlannerSetup.Create(fixture).GetUpcomingAsync(_none);

        Assert.Equal(["Bald", "Spaeter"], result.Select(reminder => reminder.Title));
    }

    [Fact]
    public async Task GetUpcomingAsync_ErledigtGeloeschtOderListeGeloescht_WirdNichtGeplant()
    {
        var (fixture, listId) = await CreateAsync();
        using var _ = fixture;
        var other = await fixture.Service.CreateAsync("Weg", _none);
        var soon = _now.DateTime.AddHours(2);
        var done = await PlannerSetup.AddAsync(fixture, listId, "Erledigt", soon);
        var deleted = await PlannerSetup.AddAsync(fixture, listId, "Geloescht", soon);
        await PlannerSetup.AddAsync(fixture, other.Id, "In geloeschter Liste", soon);
        await PlannerSetup.AddAsync(fixture, listId, "Offen", soon);
        await fixture.TaskService.SetCompletedAsync(done, true, _none);
        await fixture.TaskService.DeleteAsync(deleted, _none);
        await fixture.Service.DeleteAsync(other.Id, _none);

        var result = await PlannerSetup.Create(fixture).GetUpcomingAsync(_none);

        Assert.Equal("Offen", Assert.Single(result).Title);
    }

    [Fact]
    public async Task GetUpcomingAsync_AufgabeImEingang_WirdGeplant()
    {
        var (fixture, _) = await CreateAsync();
        using var __ = fixture;
        var inbox = (await fixture.Service.GetListsAsync(_none)).Single(list => list.IsInbox);
        var id = await PlannerSetup.AddAsync(fixture, inbox.Id, "Anruf", _now.DateTime.AddHours(3));

        var result = await PlannerSetup.Create(fixture).GetUpcomingAsync(_none);

        Assert.Equal(id, Assert.Single(result).TaskId);
    }

    [Fact]
    public async Task GetMissedAsync_ZeitraumAndroidUndDesktop_LiefertNurVerpassteImZeitraum()
    {
        var (fixture, listId) = await CreateAsync();
        using var _ = fixture;
        await PlannerSetup.AddAsync(fixture, listId, "Vor 2 Stunden", _now.DateTime.AddHours(-2));
        await PlannerSetup.AddAsync(fixture, listId, "Vor 3 Tagen", _now.DateTime.AddDays(-3));
        await PlannerSetup.AddAsync(fixture, listId, "Vor 8 Tagen", _now.DateTime.AddDays(-8));
        await PlannerSetup.AddAsync(fixture, listId, "Kommt noch", _now.DateTime.AddHours(2));
        var planner = PlannerSetup.Create(fixture);

        var android = await planner.GetMissedAsync(MissedReminderWindows.Android, _none);
        var desktop = await planner.GetMissedAsync(MissedReminderWindows.Desktop, _none);

        Assert.Equal(["Vor 2 Stunden"], android.Select(reminder => reminder.Title));
        Assert.Equal(["Vor 3 Tagen", "Vor 2 Stunden"], desktop.Select(reminder => reminder.Title));
    }

    [Fact]
    public async Task GetMissedAsync_ErinnerungGenauJetzt_IstVerpasstUndNichtMehrGeplant()
    {
        var (fixture, listId) = await CreateAsync();
        using var _ = fixture;
        await PlannerSetup.AddAsync(fixture, listId, "Jetzt", _now.DateTime);
        var planner = PlannerSetup.Create(fixture);

        var missed = await planner.GetMissedAsync(TimeSpan.FromHours(1), _none);
        var upcoming = await planner.GetUpcomingAsync(_none);

        Assert.Single(missed);
        Assert.Empty(upcoming);
    }

    [Fact]
    public async Task GetMissedAsync_NegativerZeitraum_WirdAbgewiesen()
    {
        var (fixture, _) = await CreateAsync();
        using var __ = fixture;

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => PlannerSetup.Create(fixture).GetMissedAsync(TimeSpan.FromMinutes(-1), _none));
    }
}
