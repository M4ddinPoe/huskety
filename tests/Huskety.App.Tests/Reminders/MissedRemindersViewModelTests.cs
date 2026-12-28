using Huskety.App.Resources;
using Huskety.App.ViewModels.Reminders;

namespace Huskety.App.Tests.Reminders;

/// <summary>US-502b: Leiste "verpasste Erinnerungen" und das Flyout zum Abhaken oder Oeffnen.</summary>
public sealed class MissedRemindersViewModelTests
{
    private static readonly CancellationToken _none = CancellationToken.None;
    private readonly List<(Guid ListId, Guid TaskId)> _opened = [];
    private int _refreshed;

    private MissedRemindersViewModel Create() => new((listId, taskId) => _opened.Add((listId, taskId)));

    private Task AttachAsync(MissedRemindersViewModel viewModel, LoopSetup setup) =>
        viewModel.AttachAsync(setup.NewMissed(), setup.Fixture.TaskService, () =>
        {
            _refreshed++;
            return Task.CompletedTask;
        });

    private static async Task<LoopSetup> WithMissedAsync(params string[] titles)
    {
        var setup = await LoopSetup.CreateAsync();
        for (var i = 0; i < titles.Length; i++)
        {
            await setup.AddAsync(titles[i], TimeSpan.FromHours(-titles.Length + i));
        }

        return setup;
    }

    [Fact]
    public async Task AttachAsync_DreiVerpasst_ZeigtLeisteMitZahl()
    {
        using var setup = await WithMissedAsync("A", "B", "C");
        var viewModel = Create();

        await AttachAsync(viewModel, setup);

        Assert.True(viewModel.HasAny);
        Assert.Equal(Strings.Format(nameof(Strings.MissedRemindersMany), 3), viewModel.CountText);
        Assert.Equal(["A", "B", "C"], viewModel.Items.Select(item => item.Title));
    }

    [Fact]
    public async Task AttachAsync_EineVerpasst_NenntSieImSingular()
    {
        using var setup = await WithMissedAsync("A");
        var viewModel = Create();

        await AttachAsync(viewModel, setup);

        Assert.Equal(Strings.MissedRemindersOne, viewModel.CountText);
    }

    [Fact]
    public async Task AttachAsync_KeineVerpasst_ZeigtKeineLeiste()
    {
        using var setup = await LoopSetup.CreateAsync();
        var viewModel = Create();

        await AttachAsync(viewModel, setup);

        Assert.False(viewModel.HasAny);
    }

    [Fact]
    public async Task AttachAsync_NeuaufbauNachSprachwechsel_LiestNichtErneut()
    {
        using var setup = await WithMissedAsync("A");
        var viewModel = Create();
        await AttachAsync(viewModel, setup);

        await AttachAsync(viewModel, setup);

        Assert.Single(viewModel.Items);
    }

    [Fact]
    public async Task AttachAsync_NaechsterStart_ZeigtSieNichtErneut()
    {
        using var setup = await WithMissedAsync("A");
        await AttachAsync(Create(), setup);
        var nextStart = Create();

        await AttachAsync(nextStart, setup);

        Assert.False(nextStart.HasAny);
    }

    [Fact]
    public async Task ToggleCommand_Abgehakt_SpeichertUndNimmtSieAusDemFlyout()
    {
        using var setup = await WithMissedAsync("A", "B");
        var viewModel = Create();
        await AttachAsync(viewModel, setup);
        var item = viewModel.Items[0];

        item.IsCompleted = true;
        await item.ToggleCommand.ExecuteAsync(null);

        var tasks = await setup.Fixture.TaskService.GetTasksAsync(setup.ListId, _none);
        Assert.True(tasks.Single(task => task.Id == item.TaskId).Completed);
        Assert.Equal(["B"], viewModel.Items.Select(other => other.Title));
        Assert.Equal(Strings.MissedRemindersOne, viewModel.CountText);
        Assert.Equal(1, _refreshed);
    }

    [Fact]
    public async Task ToggleCommand_LetzteAbgehakt_BlendetLeisteAusUndSchliesstFlyout()
    {
        using var setup = await WithMissedAsync("A");
        var viewModel = Create();
        await AttachAsync(viewModel, setup);
        var closed = 0;
        viewModel.CloseRequested += (_, _) => closed++;

        viewModel.Items[0].IsCompleted = true;
        await viewModel.Items[0].ToggleCommand.ExecuteAsync(null);

        Assert.False(viewModel.HasAny);
        Assert.Equal(1, closed);
    }

    [Fact]
    public async Task OpenCommand_OeffnetDieAufgabeUndSchliesstDasFlyout()
    {
        using var setup = await WithMissedAsync("A", "B");
        var viewModel = Create();
        await AttachAsync(viewModel, setup);
        var item = viewModel.Items[0];
        var closed = 0;
        viewModel.CloseRequested += (_, _) => closed++;

        item.OpenCommand.Execute(null);
        item.OpenCommand.Execute(null);

        Assert.Equal([(setup.ListId, item.TaskId)], _opened);
        Assert.Equal(1, closed);
        Assert.DoesNotContain(item, viewModel.Items);
    }

    [Fact]
    public async Task DismissCommand_SchliesstDieLeisteOhneAbzuhaken()
    {
        using var setup = await WithMissedAsync("A");
        var viewModel = Create();
        await AttachAsync(viewModel, setup);
        var taskId = viewModel.Items[0].TaskId;

        viewModel.DismissCommand.Execute(null);

        Assert.False(viewModel.HasAny);
        var tasks = await setup.Fixture.TaskService.GetTasksAsync(setup.ListId, _none);
        Assert.False(tasks.Single(task => task.Id == taskId).Completed);
    }
}
