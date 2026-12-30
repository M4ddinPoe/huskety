using Huskety.App.Application.Lists;
using Huskety.App.Application.Scan;
using Huskety.App.Resources;
using Huskety.App.Tests.Ai;
using Huskety.App.Tests.Lists;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels.Scan;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Scan;

public sealed class ScanReviewTests : IAsyncLifetime
{
    private readonly FakeScanApi _api = new();
    private readonly FakeScanPhotoSource _photos = new();
    private ListFixture? _fixture;
    private FailingTaskService? _tasks;
    private ListDto? _inbox;
    private ListDto? _shopping;

    private ListFixture Fixture => _fixture!;

    public async ValueTask InitializeAsync()
    {
        _fixture = await ListFixture.CreateAsync();
        _tasks = new FailingTaskService(_fixture.TaskService);
        _shopping = await _fixture.Service.CreateAsync("Einkauf", CancellationToken.None);
        _inbox = (await _fixture.Service.GetListsAsync(CancellationToken.None)).Single(list => list.IsInbox);
    }

    public ValueTask DisposeAsync()
    {
        _fixture?.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task ApplyCommand_AlleGewaehlt_LegtGenauDieVorschlaegeMitDatumInDerZiellisteAn()
    {
        var viewModel = await ReviewAsync(preferred: _shopping!.Id);
        var added = 0;
        viewModel.TasksAdded += () => added++;

        await viewModel.ApplyCommand.ExecuteAsync(null);

        var tasks = await Fixture.TaskService.GetTasksAsync(_shopping.Id, CancellationToken.None);
        Assert.Equal(["Milch kaufen", "Oma anrufen"], tasks.Select(task => task.Title));
        Assert.Equal(new DateOnly(2026, 12, 31), tasks[0].DueDate);
        Assert.Null(tasks[0].DueTime);
        Assert.Null(tasks[1].DueDate);
        Assert.Empty(await Fixture.TaskService.GetTasksAsync(_inbox!.Id, CancellationToken.None));
        Assert.Equal(1, added);
        Assert.False(viewModel.HasSuggestions);
        Assert.True(viewModel.ShowChoices);
        Assert.Equal(Strings.Format(nameof(Strings.ScanSavedMany), 2, "Einkauf"), viewModel.SavedText);
    }

    [Fact]
    public async Task ApplyCommand_TitelBearbeitetUndDatumGeaendertOderEntfernt_UebernimmtDieAenderungen()
    {
        _api.Items = [new("Milch kaufne", "2026-12-31"), new("Oma anrufen", "2027-01-05")];
        var viewModel = await ReviewAsync();
        viewModel.Suggestions[0].Title = "  Milch kaufen ";
        viewModel.Suggestions[0].Due = new DateTimeOffset(2027, 1, 2, 0, 0, 0, TimeSpan.FromHours(1));
        viewModel.Suggestions[1].RemoveDueCommand.Execute(null);

        await viewModel.ApplyCommand.ExecuteAsync(null);

        var tasks = await Fixture.TaskService.GetTasksAsync(_inbox!.Id, CancellationToken.None);
        Assert.Equal(["Milch kaufen", "Oma anrufen"], tasks.Select(task => task.Title));
        Assert.Equal(new DateOnly(2027, 1, 2), tasks[0].DueDate);
        Assert.Null(tasks[1].DueDate);
    }

    [Fact]
    public async Task ApplyCommand_EinerAbgewaehlt_LegtNurDenGewaehltenAn()
    {
        var viewModel = await ReviewAsync();
        viewModel.Suggestions[0].IsChosen = false;

        await viewModel.ApplyCommand.ExecuteAsync(null);

        var task = Assert.Single(await Fixture.TaskService.GetTasksAsync(_inbox!.Id, CancellationToken.None));
        Assert.Equal("Oma anrufen", task.Title);
        Assert.False(viewModel.HasSuggestions);
        Assert.Equal(Strings.Format(nameof(Strings.ScanSavedOne), Strings.Inbox), viewModel.SavedText);
    }

    [Fact]
    public async Task ApplyCommand_NichtsGewaehltOderTitelLeer_IstGesperrt()
    {
        var viewModel = await ReviewAsync();
        Assert.True(viewModel.ApplyCommand.CanExecute(null));

        viewModel.Suggestions[0].Title = "   ";
        Assert.False(viewModel.ApplyCommand.CanExecute(null));

        viewModel.Suggestions[0].IsChosen = false;
        Assert.True(viewModel.ApplyCommand.CanExecute(null));

        viewModel.Suggestions[1].IsChosen = false;
        Assert.False(viewModel.ApplyCommand.CanExecute(null));
    }

    [Fact]
    public async Task DiscardCommand_LegtNichtsAnUndZeigtWiederDieAuswahl()
    {
        var viewModel = await ReviewAsync(preferred: _shopping!.Id);
        var added = 0;
        viewModel.TasksAdded += () => added++;

        viewModel.DiscardCommand.Execute(null);

        Assert.Empty(await Fixture.TaskService.GetTasksAsync(_shopping.Id, CancellationToken.None));
        Assert.Empty(await Fixture.TaskService.GetTasksAsync(_inbox!.Id, CancellationToken.None));
        Assert.Equal(0, _tasks!.AddCalls);
        Assert.Equal(0, added);
        Assert.False(viewModel.HasSuggestions);
        Assert.True(viewModel.ShowChoices);
        Assert.False(viewModel.ShowSaved);
    }

    [Fact]
    public async Task Target_OhneZuletztGeoeffneteListe_IstDerEingang()
    {
        var viewModel = await ReviewAsync();

        Assert.Equal(_inbox!.Id, viewModel.Target?.Id);
        Assert.Equal(2, viewModel.Targets.Count);
    }

    [Fact]
    public async Task Target_ZuletztGeoeffneteListeGibtEsNichtMehr_IstDerEingang()
    {
        var viewModel = await ReviewAsync(preferred: Guid.CreateVersion7());

        Assert.Equal(_inbox!.Id, viewModel.Target?.Id);
    }

    [Fact]
    public async Task Target_AndereListeGewaehlt_LegtDortAnUndBleibtBeimNeuladenDerListen()
    {
        var viewModel = await ReviewAsync();
        viewModel.Target = viewModel.Targets.Single(target => target.Id == _shopping!.Id);

        viewModel.SetTargets(Targets(), _inbox!.Id, _inbox.Id);
        await viewModel.ApplyCommand.ExecuteAsync(null);

        Assert.Equal(2, (await Fixture.TaskService.GetTasksAsync(_shopping!.Id, CancellationToken.None)).Count);
        Assert.Empty(await Fixture.TaskService.GetTasksAsync(_inbox.Id, CancellationToken.None));
    }

    [Fact]
    public async Task ApplyCommand_ZweiteAufgabeScheitert_BehaeltNurDieUngespeicherteUndMeldetFehler()
    {
        var viewModel = await ReviewAsync();
        _tasks!.FailAddFrom = 2;
        var added = 0;
        viewModel.TasksAdded += () => added++;

        await viewModel.ApplyCommand.ExecuteAsync(null);

        Assert.Equal("Milch kaufen", Assert.Single(await Fixture.TaskService.GetTasksAsync(_inbox!.Id, CancellationToken.None)).Title);
        Assert.Equal("Oma anrufen", Assert.Single(viewModel.Suggestions).Title);
        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.ScanSaveFailed, viewModel.Message);
        Assert.False(viewModel.ShowSaved);
        Assert.Equal(1, added);
        Assert.False(viewModel.IsSaving);
    }

    [Fact]
    public async Task ApplyCommand_DatumScheitert_LoeschtDieAufgabeWiederUndBehaeltDenVorschlag()
    {
        _api.Items = [new("Milch kaufen", "2026-12-31")];
        var viewModel = await ReviewAsync();
        _tasks!.FailSetDue = true;

        await viewModel.ApplyCommand.ExecuteAsync(null);

        Assert.Empty(await Fixture.TaskService.GetTasksAsync(_inbox!.Id, CancellationToken.None));
        Assert.Single(viewModel.Suggestions);
        Assert.True(viewModel.ShowError);

        _tasks.FailSetDue = false;
        await viewModel.ApplyCommand.ExecuteAsync(null);

        var task = Assert.Single(await Fixture.TaskService.GetTasksAsync(_inbox.Id, CancellationToken.None));
        Assert.Equal(new DateOnly(2026, 12, 31), task.DueDate);
        Assert.False(viewModel.ShowError);
    }

    [Fact]
    public async Task StartCommand_WaehrendDerPruefung_BehaeltDieVorschlaege()
    {
        var viewModel = await ReviewAsync();
        viewModel.Suggestions[0].Title = "Hafermilch";

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(1, _photos.Calls);
        Assert.Equal("Hafermilch", viewModel.Suggestions[0].Title);
    }

    [Fact]
    public async Task ScanSuggestionItemViewModel_TitelLaengerAlsErlaubt_WirdGekuerzt()
    {
        _api.Items = [new(new string('a', 600), null)];

        var viewModel = await ReviewAsync();

        Assert.Equal(500, viewModel.Suggestions[0].Title.Length);
    }

    private async Task<ScanViewModel> ReviewAsync(Guid? preferred = null)
    {
        var service = new ScanService(new FakeSyncCredentials(), new FakeAiApi { AdminConfigured = true }, _api, new FakeScanImagePreparer());
        var viewModel = new ScanViewModel(service, _photos, _tasks!);
        viewModel.SetTargets(Targets(), preferred, _inbox!.Id);
        await viewModel.StartCommand.ExecuteAsync(null);
        Assert.True(viewModel.HasSuggestions);
        return viewModel;
    }

    private List<MoveTarget> Targets() => [new(_inbox!.Id, Strings.Inbox), new(_shopping!.Id, _shopping.Name)];
}
