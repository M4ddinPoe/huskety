using Huskety.App.Application.Reminders;
using Huskety.App.Infrastructure.Recognition;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class TaskDateRecognitionTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    private static async Task<(ListFixture Fixture, TasksViewModel ViewModel, Guid ListId)> CreateAsync()
    {
        var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var viewModel = new TasksViewModel(
            fixture.TaskService, fixture.NoteService, fixture.ReminderService, new DateRecognizer(fixture.Clock));
        await viewModel.ShowAsync(list.Id, list.Name);
        return (fixture, viewModel, list.Id);
    }

    [Fact]
    public async Task AddCommand_DatumImText_SetztTitelFaelligkeitUndErinnerung()
    {
        var (fixture, viewModel, listId) = await CreateAsync();
        using var _ = fixture;

        viewModel.NewTitle = "Morgen 9 Uhr Zahnarzt";
        await viewModel.AddCommand.ExecuteAsync(null);

        var item = Assert.Single(viewModel.Items);
        Assert.Equal("Zahnarzt", item.Title);
        var saved = Assert.Single(await fixture.TaskService.GetTasksAsync(listId, _none));
        Assert.Equal(new DateOnly(2026, 3, 2), saved.DueDate);
        Assert.Equal(new TimeOnly(9, 0), saved.DueTime);
        Assert.Equal(ReminderDto.At(new DateOnly(2026, 3, 2), new TimeOnly(9, 0)), await fixture.ReminderService.GetAsync(saved.Id, _none));
    }

    [Fact]
    public async Task AddCommand_DatumOhneUhrzeit_SetztKeineErinnerung()
    {
        var (fixture, viewModel, listId) = await CreateAsync();
        using var _ = fixture;

        viewModel.NewTitle = "Milch morgen";
        await viewModel.AddCommand.ExecuteAsync(null);

        var item = Assert.Single(viewModel.Items);
        Assert.Equal("Milch", item.Title);
        Assert.Null(await fixture.ReminderService.GetAsync(item.Id, _none));
    }

    [Fact]
    public async Task NewTitle_DatumImText_ZeigtErkennungVorDemSpeichern()
    {
        var (fixture, viewModel, listId) = await CreateAsync();
        using var _ = fixture;

        viewModel.NewTitle = "Zahnarzt morgen 9 Uhr";

        Assert.True(viewModel.Hint.IsVisible);
        Assert.Equal("Zahnarzt", viewModel.Hint.Current!.Title);
        Assert.Empty(viewModel.Items);
    }

    [Fact]
    public async Task Dismiss_ErkennungVerworfen_BleibtTextTitelOhneFaelligkeit()
    {
        var (fixture, viewModel, listId) = await CreateAsync();
        using var _ = fixture;
        viewModel.NewTitle = "Zahnarzt morgen";

        viewModel.Hint.DismissCommand.Execute(null);
        viewModel.NewTitle = "Zahnarzt morgen 9 Uhr";
        await viewModel.AddCommand.ExecuteAsync(null);

        Assert.False(viewModel.Hint.IsVisible);
        var item = Assert.Single(viewModel.Items);
        Assert.Equal("Zahnarzt morgen 9 Uhr", item.Title);
        Assert.Null((await fixture.TaskService.GetTasksAsync(listId, _none))[0].DueDate);
    }

    [Fact]
    public async Task NewTitle_NachVerwerfenLeer_ErkenntWiederNeu()
    {
        var (fixture, viewModel, listId) = await CreateAsync();
        using var _ = fixture;
        viewModel.NewTitle = "Zahnarzt morgen";
        viewModel.Hint.DismissCommand.Execute(null);

        viewModel.NewTitle = string.Empty;
        viewModel.NewTitle = "Brot heute";

        Assert.True(viewModel.Hint.IsVisible);
    }
}
