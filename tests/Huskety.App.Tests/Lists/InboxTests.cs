using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Lists;

public sealed class InboxTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task GetListsAsync_FrischeDatenbank_LiefertEingangAlsErsteListe()
    {
        using var fixture = await ListFixture.CreateAsync();
        await fixture.Service.CreateAsync("A", _none);

        var lists = await fixture.Service.GetListsAsync(_none);

        Assert.True(lists[0].IsInbox);
        Assert.Equal(TodoList.InboxIdFor(LocalUser.Id), lists[0].Id);
        Assert.Equal(["Inbox", "A"], lists.Select(list => list.Name));
    }

    [Fact]
    public async Task GetListsAsync_MehrfachUndParallel_LegtEingangNurEinmalAn()
    {
        using var fixture = await ListFixture.CreateAsync();

        await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            Task.Run(() => fixture.Service.GetListsAsync(_none), TestContext.Current.CancellationToken)));
        await fixture.Service.GetListsAsync(_none);

        var stored = await fixture.Lists.ListAsync(_none);
        Assert.Single(stored, list => list.IsInbox);
    }

    [Fact]
    public async Task GetListsAsync_EingangSoftGeloescht_ReaktiviertEingang()
    {
        using var fixture = await ListFixture.CreateAsync();
        var inboxId = (await fixture.Service.GetListsAsync(_none))[0].Id;
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        var inbox = await fixture.Lists.FindAsync(inboxId, _none);
        await fixture.Lists.SaveAsync(inbox!.MarkDeleted(fixture.Clock.GetUtcNow()), _none);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));

        var lists = await fixture.Service.GetListsAsync(_none);

        Assert.True(lists[0].IsInbox);
        Assert.Equal(inboxId, lists[0].Id);
        var stored = await fixture.Lists.FindAsync(inboxId, _none);
        Assert.False(stored!.Deleted.Value);
        Assert.Single(await fixture.Lists.ListAsync(_none), list => list.IsInbox);
    }

    [Fact]
    public async Task DeleteAsync_Eingang_WirftUndBehaeltEingang()
    {
        using var fixture = await ListFixture.CreateAsync();
        var inbox = (await fixture.Service.GetListsAsync(_none))[0];

        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Service.DeleteAsync(inbox.Id, _none));

        Assert.Contains(await fixture.Service.GetListsAsync(_none), list => list.IsInbox);
    }

    [Fact]
    public async Task UpdateAsync_Eingang_WirftInvalidOperationException()
    {
        using var fixture = await ListFixture.CreateAsync();
        var inbox = (await fixture.Service.GetListsAsync(_none))[0];

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.UpdateAsync(inbox.Id, "Anders", inbox.Color, inbox.Icon, _none));
    }

    [Fact]
    public async Task MoveAsync_Eingang_WirftKeyNotFoundException()
    {
        using var fixture = await ListFixture.CreateAsync();
        var inbox = (await fixture.Service.GetListsAsync(_none))[0];

        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.Service.MoveAsync(inbox.Id, 1, _none));
    }

    [Fact]
    public async Task MoveListAsync_EingangInOrdner_WirftInvalidOperationException()
    {
        using var fixture = await ListFixture.CreateAsync();
        var inbox = (await fixture.Service.GetListsAsync(_none))[0];
        var folder = await fixture.Folders.CreateAsync("Ordner", _none);

        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Folders.MoveListAsync(inbox.Id, folder.Id, _none));
    }

    [Fact]
    public async Task CreateAsync_NachEingang_BeginntMitSortierwertNull()
    {
        using var fixture = await ListFixture.CreateAsync();
        await fixture.Service.GetListsAsync(_none);

        var created = await fixture.Service.CreateAsync("A", _none);

        var stored = await fixture.Lists.FindAsync(created.Id, _none);
        Assert.Equal(0, stored!.SortOrder.Value);
    }
}
