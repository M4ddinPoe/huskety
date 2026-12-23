using Huskety.App.Application.Notes;
using Huskety.App.Application.Today;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Tasks;
using Huskety.App.ViewModels.Today;

namespace Huskety.App.Tests;

public sealed class MainViewModelRevertTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    private static async Task<(MainViewModel Main, SwitchableNoteService Notes)> CreateOpenWithUnsavedNoteAsync(ListFixture fixture)
    {
        var list = await fixture.Service.CreateAsync("Einkauf", _none);
        await fixture.Service.CreateAsync("Zweite", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        await fixture.TaskService.SetDueAsync(task.Id, new DateOnly(2026, 3, 1), null, _none);
        var lists = new ListsViewModel(fixture.Service, fixture.Folders);
        await lists.LoadCommand.ExecuteAsync(null);
        var notes = new SwitchableNoteService(fixture.NoteService);
        var tasks = new TasksViewModel(fixture.TaskService, notes, fixture.ReminderService, clock: fixture.Clock);
        var service = new TodayService(fixture.Tasks, fixture.Lists, fixture.Notes, fixture.Clock);
        var today = new TodayViewModel(service, fixture.TaskService, fixture.Clock);
        await today.ReloadAsync();
        var main = new MainViewModel(lists, tasks, today);

        main.Lists.Selected = main.Lists.Items[0];
        await WaitUntilAsync(() => main.Tasks.Items.Count == 1);
        main.Tasks.SelectCommand.Execute(main.Tasks.Items[0]);
        await WaitUntilAsync(() => main.Tasks.Items[0].Note!.IsOpen);
        main.Tasks.Items[0].Note!.Text = "Entwurf";
        notes.Fail = true;
        return (main, notes);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    [Fact]
    public async Task OnListSelected_NotizSpeichernScheitert_KehrtZurAlteListeZurueck()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, _) = await CreateOpenWithUnsavedNoteAsync(fixture);
        var first = main.Lists.Items[0];

        main.Lists.Selected = main.Lists.Items[1];
        await WaitUntilAsync(() => ReferenceEquals(main.Lists.Selected, first));

        Assert.Equal("Einkauf", main.Tasks.ListName);
        Assert.Equal("Milch", Assert.Single(main.Tasks.Items).Title);
        Assert.True(main.Tasks.Items[0].Note!.HasUnsavedText);
    }

    [Fact]
    public async Task SelectCommand_HeuteNotizSpeichernScheitert_BleibtBeiDerListeUndVerlaesstHeuteNicht()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, _) = await CreateOpenWithUnsavedNoteAsync(fixture);
        var first = main.Lists.Items[0];

        main.Today!.SelectCommand.Execute(null);
        await WaitUntilAsync(() => ReferenceEquals(main.Lists.Selected, first));

        Assert.False(main.Today.IsSelected);
        Assert.Equal("Einkauf", main.Tasks.ListName);
    }

    [Fact]
    public async Task OnListSelected_NotizSpeichernWiederMoeglich_WechseltDieListe()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, notes) = await CreateOpenWithUnsavedNoteAsync(fixture);
        notes.Fail = false;

        main.Lists.Selected = main.Lists.Items[1];
        await WaitUntilAsync(() => main.Tasks.ListName == "Zweite");

        Assert.Equal("Zweite", main.Lists.Selected?.Name);
    }

    private sealed class SwitchableNoteService(INoteService inner) : INoteService
    {
        public bool Fail { get; set; }

        public Task<string> GetAsync(Guid taskId, CancellationToken cancellationToken) =>
            inner.GetAsync(taskId, cancellationToken);

        public Task<bool> SaveAsync(Guid taskId, string text, CancellationToken cancellationToken) =>
            Fail ? throw new InvalidOperationException("Speichern scheitert.") : inner.SaveAsync(taskId, text, cancellationToken);
    }
}
