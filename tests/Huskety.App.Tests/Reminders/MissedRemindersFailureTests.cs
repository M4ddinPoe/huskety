using Huskety.App.Application.Reminders;
using Huskety.App.ViewModels.Reminders;

namespace Huskety.App.Tests.Reminders;

/// <summary>US-502b: Fehlerpfade der Leiste "verpasste Erinnerungen".</summary>
public sealed class MissedRemindersFailureTests
{
    private static readonly ReminderNoticeDto _notice = new(Guid.CreateVersion7(), Guid.CreateVersion7(), "A", "Liste", false);

    [Fact]
    public async Task AttachAsync_LesenScheitert_ZeigtKeineLeisteUndVersuchtEsBeimNaechstenAufbauErneut()
    {
        using var setup = await LoopSetup.CreateAsync();
        await setup.AddAsync("A", TimeSpan.FromHours(-1));
        var viewModel = new MissedRemindersViewModel((_, _) => { });

        await viewModel.AttachAsync(new FailingMissedReminders(failFind: true), setup.Fixture.TaskService, () => Task.CompletedTask);
        Assert.False(viewModel.HasAny);
        await viewModel.AttachAsync(setup.NewMissed(), setup.Fixture.TaskService, () => Task.CompletedTask);

        Assert.Single(viewModel.Items);
    }

    [Fact]
    public async Task AttachAsync_MerkenScheitert_ZeigtDieLeisteTrotzdem()
    {
        using var setup = await LoopSetup.CreateAsync();
        var viewModel = new MissedRemindersViewModel((_, _) => { });

        await viewModel.AttachAsync(new FailingMissedReminders(failFind: false), setup.Fixture.TaskService, () => Task.CompletedTask);

        Assert.True(viewModel.HasAny);
    }

    [Fact]
    public async Task ToggleCommand_SpeichernScheitert_SetztHaekchenZurueckUndZeigtFehler()
    {
        var item = new MissedReminderItemViewModel(
            _notice, _ => throw new InvalidOperationException("Datenbank gesperrt"), _ => { })
        {
            IsCompleted = true,
        };

        await item.ToggleCommand.ExecuteAsync(null);

        Assert.False(item.IsCompleted);
        Assert.True(item.SaveFailed);
    }

    private sealed class FailingMissedReminders(bool failFind) : IMissedReminders
    {
        public Task<IReadOnlyList<MissedReminderDto>> FindAsync(CancellationToken cancellationToken) => failFind
            ? throw new InvalidOperationException("Lesefehler")
            : Task.FromResult<IReadOnlyList<MissedReminderDto>>([new MissedReminderDto(_notice, new DateTime(2026, 3, 1, 11, 0, 0))]);

        public Task MarkShownAsync(IReadOnlyCollection<MissedReminderDto> reminders, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Schreibfehler");
    }
}
