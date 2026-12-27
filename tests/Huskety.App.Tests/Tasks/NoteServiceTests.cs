using Huskety.App.Application.Notes;
using Huskety.App.Tests.Lists;

namespace Huskety.App.Tests.Tasks;

public sealed class NoteServiceTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task SaveAsync_Text_WirdGespeichertUndGelesen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var task = await AddTaskAsync(fixture);

        var hasNote = await fixture.NoteService.SaveAsync(task.Id, "**Wichtig** [Link](https://example.org)", _none);

        Assert.True(hasNote);
        Assert.Equal("**Wichtig** [Link](https://example.org)", await fixture.NoteService.GetAsync(task.Id, _none));
    }

    [Fact]
    public async Task GetTasksAsync_AufgabeMitNotiz_HatHasNote()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var with = await fixture.TaskService.AddAsync(list.Id, "Mit", _none);
        await fixture.TaskService.AddAsync(list.Id, "Ohne", _none);
        await fixture.NoteService.SaveAsync(with.Id, "Text", _none);

        var tasks = await fixture.TaskService.GetTasksAsync(list.Id, _none);

        Assert.Equal([true, false], tasks.Select(task => task.HasNote));
    }

    [Fact]
    public async Task SaveAsync_NurLeerraum_LeertDieNotiz()
    {
        using var fixture = await ListFixture.CreateAsync();
        var task = await AddTaskAsync(fixture);
        await fixture.NoteService.SaveAsync(task.Id, "Text", _none);

        var hasNote = await fixture.NoteService.SaveAsync(task.Id, "  \n ", _none);

        Assert.False(hasNote);
        Assert.Equal(string.Empty, await fixture.NoteService.GetAsync(task.Id, _none));
        Assert.Equal(string.Empty, (await fixture.Tasks.FindAsync(task.Id, _none))!.Note.Value);
    }

    [Fact]
    public async Task SaveAsync_NachLeeren_SetztNeuenText()
    {
        using var fixture = await ListFixture.CreateAsync();
        var task = await AddTaskAsync(fixture);
        await fixture.NoteService.SaveAsync(task.Id, "Eins", _none);
        await fixture.NoteService.SaveAsync(task.Id, string.Empty, _none);

        await fixture.NoteService.SaveAsync(task.Id, "Zwei", _none);

        Assert.Equal("Zwei", await fixture.NoteService.GetAsync(task.Id, _none));
    }

    [Fact]
    public async Task SaveAsync_LeerOhneNotiz_AendertNichts()
    {
        using var fixture = await ListFixture.CreateAsync();
        var task = await AddTaskAsync(fixture);
        var before = (await fixture.Tasks.FindAsync(task.Id, _none))!;
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));

        await fixture.NoteService.SaveAsync(task.Id, " ", _none);

        Assert.Equal(before.Note, (await fixture.Tasks.FindAsync(task.Id, _none))!.Note);
    }

    [Fact]
    public async Task SaveAsync_GleicherText_BehaeltDenZeitstempel()
    {
        using var fixture = await ListFixture.CreateAsync();
        var task = await AddTaskAsync(fixture);
        await fixture.NoteService.SaveAsync(task.Id, "Text", _none);
        var before = (await fixture.Tasks.FindAsync(task.Id, _none))!;
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));

        await fixture.NoteService.SaveAsync(task.Id, "Text", _none);

        Assert.Equal(before.Note, (await fixture.Tasks.FindAsync(task.Id, _none))!.Note);
    }

    [Fact]
    public async Task SaveAsync_ZuLang_WirftArgumentException()
    {
        using var fixture = await ListFixture.CreateAsync();
        var task = await AddTaskAsync(fixture);

        await Assert.ThrowsAsync<ArgumentException>(
            () => fixture.NoteService.SaveAsync(task.Id, new string('a', INoteService.MaxLength + 1), _none));
    }

    [Fact]
    public async Task SaveAsync_HoechstLaenge_WirdGespeichert()
    {
        using var fixture = await ListFixture.CreateAsync();
        var task = await AddTaskAsync(fixture);

        var hasNote = await fixture.NoteService.SaveAsync(task.Id, new string('a', INoteService.MaxLength), _none);

        Assert.True(hasNote);
    }

    [Fact]
    public async Task SaveAsync_UnbekannteAufgabe_WirftKeyNotFoundException()
    {
        using var fixture = await ListFixture.CreateAsync();

        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.NoteService.SaveAsync(Guid.NewGuid(), "x", _none));
    }

    [Fact]
    public async Task GetTasksAsync_NotizEinerAnderenListe_ZaehltNichtMit()
    {
        using var fixture = await ListFixture.CreateAsync();
        var first = await fixture.Service.CreateAsync("Eins", _none);
        var second = await fixture.Service.CreateAsync("Zwei", _none);
        var other = await fixture.TaskService.AddAsync(second.Id, "Andere", _none);
        var own = await fixture.TaskService.AddAsync(first.Id, "Eigene", _none);
        await fixture.NoteService.SaveAsync(other.Id, "Text", _none);

        var tasks = await fixture.TaskService.GetTasksAsync(first.Id, _none);

        Assert.Equal(own.Id, Assert.Single(tasks).Id);
        Assert.False(tasks[0].HasNote);
    }

    private static async Task<Huskety.App.Application.Tasks.TaskDto> AddTaskAsync(ListFixture fixture)
    {
        var list = await fixture.Service.CreateAsync("Liste", _none);
        return await fixture.TaskService.AddAsync(list.Id, "Aufgabe", _none);
    }
}
