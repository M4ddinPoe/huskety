using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class CompletedSectionTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task GetCompletedExpandedAsync_NeueListe_IstEingeklappt()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);

        Assert.False(await fixture.TaskService.GetCompletedExpandedAsync(list.Id, _none));
    }

    [Fact]
    public async Task SetCompletedExpandedAsync_NurDieseListe_AndereBleibtEingeklappt()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var other = await fixture.Service.CreateAsync("Andere", _none);

        await fixture.TaskService.SetCompletedExpandedAsync(list.Id, true, _none);

        Assert.True(await fixture.TaskService.GetCompletedExpandedAsync(list.Id, _none));
        Assert.False(await fixture.TaskService.GetCompletedExpandedAsync(other.Id, _none));
    }

    [Fact]
    public async Task SetCompletedExpandedAsync_GeloeschteListe_WirftKeyNotFound()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.Service.DeleteAsync(list.Id, _none);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.TaskService.SetCompletedExpandedAsync(list.Id, true, _none));
    }

    [Fact]
    public async Task Sections_Abhaken_VerschiebtZeileInDenErledigtBereich()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "A", _none);
        await fixture.TaskService.AddAsync(list.Id, "B", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);

        viewModel.Items[0].IsCompleted = true;

        Assert.Equal(["B"], viewModel.Sections.Open.Select(item => item.Title));
        Assert.Equal(["A"], viewModel.Sections.Done.Select(item => item.Title));
        Assert.True(viewModel.Sections.HasDone);
    }

    [Fact]
    public async Task ToggleCompletedCommand_Umschalten_MerktSichDenZustandJeListe()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var other = await fixture.Service.CreateAsync("Andere", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);

        await viewModel.ToggleCompletedCommand.ExecuteAsync(null);
        await viewModel.ShowAsync(other.Id, other.Name);
        Assert.False(viewModel.CompletedExpanded);
        await viewModel.ShowAsync(list.Id, list.Name);

        Assert.True(viewModel.CompletedExpanded);
    }

    [Fact]
    public async Task ToggleCompletedCommand_SpeichernScheitert_MeldetFehlerUndBehaeltAnzeige()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var gated = new GatedTaskService(fixture.TaskService) { FailCompletedExpandedWrite = true };
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);

        await viewModel.ToggleCompletedCommand.ExecuteAsync(null);

        Assert.True(viewModel.CompletedFailed);
        Assert.True(viewModel.CompletedExpanded);
    }

    [Fact]
    public async Task ReorderOpenAsync_MitErledigtenDazwischen_BehaeltErledigteAmPlatz()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "A", _none);
        var done = await fixture.TaskService.AddAsync(list.Id, "X", _none);
        await fixture.TaskService.AddAsync(list.Id, "B", _none);
        await fixture.TaskService.SetCompletedAsync(done.Id, true, _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);

        await viewModel.ReorderOpenAsync(viewModel.Sections.Open[1], 0);

        Assert.Equal(["B", "A"], viewModel.Sections.Open.Select(item => item.Title));
        Assert.Equal(["X"], viewModel.Sections.Done.Select(item => item.Title));
    }
}
