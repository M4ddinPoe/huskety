using Huskety.App.Application.Today;
using Huskety.App.Tests.Lists;

namespace Huskety.App.Tests.Today;

public sealed class TodayServiceTests
{
    private static readonly CancellationToken _none = CancellationToken.None;
    private static readonly DateOnly _today = new(2026, 3, 1);

    private static async Task<Guid> AddDueAsync(ListFixture fixture, Guid listId, string title, DateOnly? day, TimeOnly? clock = null)
    {
        var task = await fixture.TaskService.AddAsync(listId, title, _none);
        await fixture.TaskService.SetDueAsync(task.Id, day, clock, _none);
        return task.Id;
    }

    private static TodayService Create(ListFixture fixture) => new(fixture.Tasks, fixture.Lists, fixture.Notes, fixture.Clock);

    [Fact]
    public async Task GetTodayAsync_FaelligkeitenAusMehrerenListen_ZeigtHeuteUndUeberfaelligeMitListenname()
    {
        using var fixture = await ListFixture.CreateAsync();
        var shop = await fixture.Service.CreateAsync("Einkauf", _none);
        var work = await fixture.Service.CreateAsync("Arbeit", _none);
        await AddDueAsync(fixture, shop.Id, "Milch", _today);
        await AddDueAsync(fixture, work.Id, "Bericht", _today.AddDays(-2));

        var result = await Create(fixture).GetTodayAsync(_none);

        Assert.Equal(["Bericht", "Milch"], result.Select(task => task.Title));
        Assert.Equal(["Arbeit", "Einkauf"], result.Select(task => task.ListName));
    }

    [Fact]
    public async Task GetTodayAsync_ZukunftOhneFaelligkeitErledigtGeloescht_WirdAusgeblendet()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await AddDueAsync(fixture, list.Id, "Morgen", _today.AddDays(1));
        await AddDueAsync(fixture, list.Id, "Ohne", null);
        var done = await AddDueAsync(fixture, list.Id, "Erledigt", _today);
        var deleted = await AddDueAsync(fixture, list.Id, "Geloescht", _today);
        await fixture.TaskService.SetCompletedAsync(done, true, _none);
        await fixture.TaskService.DeleteAsync(deleted, _none);

        var result = await Create(fixture).GetTodayAsync(_none);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetTodayAsync_AufgabeMitNotiz_MeldetNotizUndAussehenDerListe()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.Service.UpdateAsync(list.Id, "Liste", "#2E9E6A", "Leaf", _none);
        var noted = await AddDueAsync(fixture, list.Id, "A", _today);
        await AddDueAsync(fixture, list.Id, "B", _today);
        await fixture.NoteService.SaveAsync(noted, "Text", _none);

        var result = await Create(fixture).GetTodayAsync(_none);

        Assert.True(result.Single(task => task.Id == noted).HasNote);
        Assert.False(result.Single(task => task.Id != noted).HasNote);
        Assert.All(result, task => Assert.Equal(("#2E9E6A", "Leaf"), (task.ListColor, task.ListIcon)));
    }

    [Fact]
    public async Task GetTodayAsync_ListeGeloescht_ZeigtIhreAufgabenNicht()
    {
        using var fixture = await ListFixture.CreateAsync();
        var gone = await fixture.Service.CreateAsync("Weg", _none);
        var kept = await fixture.Service.CreateAsync("Bleibt", _none);
        await AddDueAsync(fixture, gone.Id, "A", _today);
        await AddDueAsync(fixture, kept.Id, "B", _today);
        await fixture.Service.DeleteAsync(gone.Id, _none);

        var result = await Create(fixture).GetTodayAsync(_none);

        Assert.Equal("B", Assert.Single(result).Title);
    }

    [Fact]
    public async Task GetTodayAsync_UhrzeitSchonVorbei_BleibtHeuteUndIstUeberfaellig()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await AddDueAsync(fixture, list.Id, "Frueh", _today, new TimeOnly(7, 0));
        await AddDueAsync(fixture, list.Id, "Spaet", _today, new TimeOnly(18, 0));
        await AddDueAsync(fixture, list.Id, "Ganztags", _today);

        var result = await Create(fixture).GetTodayAsync(_none);

        Assert.Equal(["Frueh", "Spaet", "Ganztags"], result.Select(task => task.Title));
        Assert.Equal([true, false, false], result.Select(task => task.IsOverdue));
    }

    [Fact]
    public async Task GetTodayAsync_AufgabeImEingang_KennzeichnetDenEingang()
    {
        using var fixture = await ListFixture.CreateAsync();
        var inbox = (await fixture.Service.GetListsAsync(_none)).Single(list => list.IsInbox);
        await AddDueAsync(fixture, inbox.Id, "Anruf", _today);

        var result = await Create(fixture).GetTodayAsync(_none);

        Assert.True(Assert.Single(result).ListIsInbox);
    }

    [Fact]
    public async Task GetTodayAsync_TagWechselt_ZaehltMorgenAlsHeute()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await AddDueAsync(fixture, list.Id, "Morgen", _today.AddDays(1));
        fixture.Clock.Advance(TimeSpan.FromHours(16));

        var result = await Create(fixture).GetTodayAsync(_none);

        var task = Assert.Single(result);
        Assert.False(task.IsOverdue);
    }
}
