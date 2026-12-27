using Huskety.App.Application.Reminders;
using Huskety.App.Application.Tasks;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class ScheduleViewModelTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    private static async Task<(ListFixture Fixture, TaskDto Task, Guid ListId)> CreateAsync()
    {
        var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Aufgabe", _none);
        return (fixture, task, list.Id);
    }

    private static async Task WaitForAsync(Func<Task<bool>> condition)
    {
        for (var attempt = 0; attempt < 200; attempt++)
        {
            if (await condition())
            {
                return;
            }

            await Task.Delay(10);
        }

        Assert.Fail("Zustand wurde nicht erreicht.");
    }

    [Fact]
    public async Task Date_Gesetzt_WirdLokalGespeichert()
    {
        var (fixture, task, listId) = await CreateAsync();
        using var _ = fixture;
        var due = new DueViewModel(task, fixture.TaskService);

        due.Date = new DateTimeOffset(2026, 3, 14, 0, 0, 0, TimeSpan.FromHours(-7));
        due.Time = new TimeSpan(9, 0, 0);

        await WaitForAsync(async () =>
            (await fixture.TaskService.GetTasksAsync(listId, _none)) is [{ DueDate: { } day, DueTime: { } clock }]
            && day == new DateOnly(2026, 3, 14) && clock == new TimeOnly(9, 0));
        Assert.True(due.HasDate);
    }

    [Fact]
    public async Task Date_Entfernt_LoeschtAuchDieUhrzeit()
    {
        var (fixture, task, listId) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(task.Id, new DateOnly(2026, 3, 14), new TimeOnly(9, 0), _none);
        var shown = Assert.Single(await fixture.TaskService.GetTasksAsync(listId, _none));
        var due = new DueViewModel(shown, fixture.TaskService);

        due.ClearCommand.Execute(null);

        Assert.Null(due.Time);
        await WaitForAsync(async () =>
            (await fixture.TaskService.GetTasksAsync(listId, _none)) is [{ DueDate: null, DueTime: null }]);
    }

    [Fact]
    public async Task Date_VergangenerTag_ZeigtUeberfaelligNachDemSpeichern()
    {
        var (fixture, task, _) = await CreateAsync();
        using var _ = fixture;
        var due = new DueViewModel(task, fixture.TaskService);

        due.Date = new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero);

        await WaitForAsync(() => Task.FromResult(due.IsOverdue));
        Assert.False(due.Failed);
    }

    [Fact]
    public async Task Reminder_FesteZeit_WirdGespeichertUndErsetztDieAuswahlVorFaelligkeit()
    {
        var (fixture, task, _) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(task.Id, new DateOnly(2026, 3, 14), null, _none);
        var reminder = new ReminderViewModel(task.Id, fixture.ReminderService, hasDueDate: true);
        await reminder.LoadAsync();
        reminder.SelectedOffset = reminder.Offsets[2];
        await WaitForAsync(async () => await fixture.ReminderService.GetAsync(task.Id, _none) is { Time: { } time } && time == new TimeOnly(8, 55));

        reminder.RemindDate = new DateTimeOffset(2026, 3, 10, 0, 0, 0, TimeSpan.Zero);
        reminder.RemindTime = new TimeSpan(8, 0, 0);

        await WaitForAsync(async () => await fixture.ReminderService.GetAsync(task.Id, _none) is { Date: { } day } && day == new DateOnly(2026, 3, 10));
        Assert.Null(reminder.SelectedOffset.Minutes);
    }

    [Fact]
    public async Task Reminder_Entfernen_LoeschtDieErinnerung()
    {
        var (fixture, task, _) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(task.Id, new DateOnly(2026, 3, 14), null, _none);
        await fixture.ReminderService.SetAsync(task.Id, ReminderDto.Before(0), _none);
        var reminder = new ReminderViewModel(task.Id, fixture.ReminderService, hasDueDate: true);
        await reminder.LoadAsync();

        reminder.ClearCommand.Execute(null);

        await WaitForAsync(async () => await fixture.ReminderService.GetAsync(task.Id, _none) is null);
    }

    [Fact]
    public async Task Reminder_BeidePickerGeleert_LoeschtDieFesteErinnerung()
    {
        var (fixture, task, _) = await CreateAsync();
        using var _ = fixture;
        await fixture.ReminderService.SetAsync(task.Id, ReminderDto.At(new DateOnly(2026, 3, 10), new TimeOnly(8, 0)), _none);
        var reminder = new ReminderViewModel(task.Id, fixture.ReminderService, hasDueDate: false);
        await reminder.LoadAsync();

        reminder.RemindDate = null;
        reminder.RemindTime = null;

        await WaitForAsync(async () => await fixture.ReminderService.GetAsync(task.Id, _none) is null);
        Assert.False(reminder.Failed);
    }

    [Fact]
    public async Task Reminder_FaelligkeitEntfernt_SetztRelativeAuswahlZurueck()
    {
        var (fixture, task, _) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(task.Id, new DateOnly(2026, 3, 14), null, _none);
        await fixture.ReminderService.SetAsync(task.Id, ReminderDto.Before(5), _none);
        var reminder = new ReminderViewModel(task.Id, fixture.ReminderService, hasDueDate: true);
        await reminder.LoadAsync();

        reminder.HasDueDate = false;

        Assert.Null(reminder.SelectedOffset.Minutes);
    }

    [Fact]
    public async Task Date_SpeichernSchlaegtFehl_SpringtAufGespeichertenStandZurueck()
    {
        var (fixture, task, listId) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(task.Id, new DateOnly(2026, 3, 14), new TimeOnly(9, 0), _none);
        var shown = Assert.Single(await fixture.TaskService.GetTasksAsync(listId, _none));
        var due = new DueViewModel(shown, fixture.TaskService);
        await fixture.TaskService.DeleteAsync(task.Id, _none);

        due.Date = new DateTimeOffset(2026, 4, 1, 0, 0, 0, TimeSpan.Zero);

        await WaitForAsync(() => Task.FromResult(due.Failed));
        Assert.Equal(new DateTime(2026, 3, 14), due.Date!.Value.DateTime);
        Assert.Equal(new TimeSpan(9, 0, 0), due.Time);
    }

    [Fact]
    public async Task Reminder_SpeichernSchlaegtFehl_SpringtAufGespeichertenStandZurueck()
    {
        var (fixture, task, _) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(task.Id, new DateOnly(2026, 3, 14), null, _none);
        await fixture.ReminderService.SetAsync(task.Id, ReminderDto.Before(15), _none);
        var reminder = new ReminderViewModel(task.Id, fixture.ReminderService, hasDueDate: true);
        await reminder.LoadAsync();
        await fixture.TaskService.DeleteAsync(task.Id, _none);

        reminder.SelectedOffset = reminder.Offsets[1];

        await WaitForAsync(() => Task.FromResult(reminder.Failed));
        Assert.Null(reminder.SelectedOffset.Minutes);
        Assert.Equal(new TimeSpan(8, 45, 0), reminder.RemindTime);
    }
}
