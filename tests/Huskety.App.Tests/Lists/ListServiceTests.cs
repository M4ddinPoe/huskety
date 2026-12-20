using Huskety.App.Application.Lists;

namespace Huskety.App.Tests.Lists;

public sealed class ListServiceTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task CreateAsync_NeueListe_BekommtPaletteFarbeUndStandardSymbol()
    {
        using var fixture = await ListFixture.CreateAsync();

        var created = await fixture.Service.CreateAsync("  Einkauf ", _none);

        Assert.Equal("Einkauf", created.Name);
        Assert.Contains(created.Color, ListPalette.Colors);
        Assert.Equal("List", created.Icon);
    }

    [Fact]
    public async Task CreateAsync_LeererName_WirftArgumentException()
    {
        using var fixture = await ListFixture.CreateAsync();

        await Assert.ThrowsAsync<ArgumentException>(() => fixture.Service.CreateAsync("   ", _none));
    }

    [Fact]
    public async Task GetListsAsync_ZweiNeueListen_SindInAnlegereihenfolge()
    {
        using var fixture = await ListFixture.CreateAsync();
        await fixture.Service.CreateAsync("A", _none);
        await fixture.Service.CreateAsync("B", _none);

        var lists = await fixture.Service.GetListsAsync(_none);

        Assert.Equal(["A", "B"], lists.Select(list => list.Name));
    }

    [Fact]
    public async Task UpdateAsync_NurNameGeaendert_StempeltNurDenNamen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var created = await fixture.Service.CreateAsync("A", _none);
        var before = await fixture.Lists.FindAsync(created.Id, _none) ?? throw new InvalidOperationException();
        fixture.Clock.Advance(TimeSpan.FromMinutes(5));

        await fixture.Service.UpdateAsync(created.Id, "Neu", created.Color, created.Icon, _none);

        var after = await fixture.Lists.FindAsync(created.Id, _none) ?? throw new InvalidOperationException();
        Assert.Equal("Neu", after.Title.Value);
        Assert.True(after.Title.UpdatedAt > before.Title.UpdatedAt);
        Assert.Equal(before.Color.UpdatedAt, after.Color.UpdatedAt);
        Assert.Equal(before.Icon.UpdatedAt, after.Icon.UpdatedAt);
    }

    [Fact]
    public async Task UpdateAsync_FarbeUndSymbol_WerdenGespeichert()
    {
        using var fixture = await ListFixture.CreateAsync();
        var created = await fixture.Service.CreateAsync("A", _none);

        await fixture.Service.UpdateAsync(created.Id, "A", "#123abc", "House", _none);

        var list = (await fixture.Service.GetListsAsync(_none)).Single();
        Assert.Equal("#123abc", list.Color);
        Assert.Equal("House", list.Icon);
    }

    [Theory]
    [InlineData("rot", "House")]
    [InlineData("#12345", "House")]
    [InlineData("#123456", "GibtEsNicht")]
    public async Task UpdateAsync_UngueltigeFarbeOderSymbol_WirftArgumentException(string color, string icon)
    {
        using var fixture = await ListFixture.CreateAsync();
        var created = await fixture.Service.CreateAsync("A", _none);

        await Assert.ThrowsAsync<ArgumentException>(() => fixture.Service.UpdateAsync(created.Id, "A", color, icon, _none));
    }

    [Theory]
    [InlineData(2, 0, new[] { "C", "A", "B" })]
    [InlineData(0, 2, new[] { "B", "C", "A" })]
    [InlineData(1, 99, new[] { "A", "C", "B" })]
    [InlineData(1, -5, new[] { "B", "A", "C" })]
    public async Task MoveAsync_Liste_LandetAnDerNeuenPosition(int from, int to, string[] expected)
    {
        using var fixture = await ListFixture.CreateAsync();
        var created = new List<ListDto>();
        foreach (var name in new[] { "A", "B", "C" })
        {
            created.Add(await fixture.Service.CreateAsync(name, _none));
        }

        await fixture.Service.MoveAsync(created[from].Id, to, _none);

        Assert.Equal(expected, (await fixture.Service.GetListsAsync(_none)).Select(list => list.Name));
    }

    [Fact]
    public async Task DeleteAsync_ListeMitAufgaben_MarkiertListeUndAufgabenAlsGeloescht()
    {
        using var fixture = await ListFixture.CreateAsync();
        var created = await fixture.Service.CreateAsync("A", _none);
        var task = await fixture.AddTaskAsync(created.Id);

        await fixture.Service.DeleteAsync(created.Id, _none);

        Assert.Empty(await fixture.Service.GetListsAsync(_none));
        Assert.True((await fixture.Lists.FindAsync(created.Id, _none))!.Deleted.Value);
        Assert.True((await fixture.Tasks.FindAsync(task.Id, _none))!.Deleted.Value);
    }

    [Fact]
    public async Task GetListsAsync_ListeMitAufgaben_ZaehltNichtGeloeschteAufgaben()
    {
        using var fixture = await ListFixture.CreateAsync();
        var created = await fixture.Service.CreateAsync("A", _none);
        await fixture.AddTaskAsync(created.Id);
        var removed = await fixture.AddTaskAsync(created.Id);
        await fixture.Tasks.SaveAsync(removed.MarkDeleted(fixture.Clock.GetUtcNow()), _none);

        var list = (await fixture.Service.GetListsAsync(_none)).Single();

        Assert.Equal(1, list.TaskCount);
    }

    [Fact]
    public async Task DeleteAsync_UnbekannteListe_WirftKeyNotFoundException()
    {
        using var fixture = await ListFixture.CreateAsync();

        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.Service.DeleteAsync(Guid.NewGuid(), _none));
    }
}
