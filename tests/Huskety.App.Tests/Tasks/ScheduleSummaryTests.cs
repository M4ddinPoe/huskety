using Huskety.App.Resources;
using Huskety.App.Tests.Lists;
using Huskety.App.Tests.Today;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class ScheduleSummaryTests
{
    private static readonly CancellationToken _none = CancellationToken.None;
    private static readonly DateOnly _today = new(2026, 3, 1);
    private static readonly ZonedTimeProvider _clock = new(new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc);

    private static async Task<(ListFixture Fixture, Application.Tasks.TaskDto Task)> CreateAsync()
    {
        var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        return (fixture, await fixture.TaskService.AddAsync(list.Id, "Aufgabe", _none));
    }

    private static DateTimeOffset Picked(DateOnly day) => new(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    [Fact]
    public async Task SummaryText_OhneFaelligkeit_ZeigtNichtGesetztUndKeinenHinweis()
    {
        var (fixture, task) = await CreateAsync();
        using var _ = fixture;

        var due = new DueViewModel(task, fixture.TaskService, clock: _clock);

        Assert.Equal(Strings.NotSet, due.SummaryText);
        Assert.Equal(string.Empty, due.OverdueText);
        Assert.Equal(string.Empty, due.OverdueLongText);
    }

    [Fact]
    public async Task SummaryText_DatumUndUhrzeitGesetzt_NenntTagUndUhrzeit()
    {
        var (fixture, task) = await CreateAsync();
        using var _ = fixture;
        var due = new DueViewModel(task, fixture.TaskService, clock: _clock);
        var changed = new List<string?>();
        due.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        due.Date = Picked(_today.AddDays(1));
        due.Time = new TimeSpan(9, 0, 0);

        Assert.Equal(DueTexts.Summary(_today.AddDays(1), new TimeOnly(9, 0), _today), due.SummaryText);
        Assert.Contains(nameof(DueViewModel.SummaryText), changed);
    }

    [Fact]
    public async Task OverdueTexts_VergangenerTag_NennenTagUndUhrzeit()
    {
        var (fixture, task) = await CreateAsync();
        using var _ = fixture;
        var due = new DueViewModel(task, fixture.TaskService, clock: _clock);

        due.Date = Picked(_today.AddDays(-1));
        due.Time = new TimeSpan(17, 0, 0);

        var yesterday = _today.AddDays(-1);
        Assert.Equal(DueTexts.Overdue(yesterday, new TimeOnly(17, 0), _today), due.OverdueText);
        Assert.Equal(DueTexts.OverdueLong(yesterday, new TimeOnly(17, 0), _today), due.OverdueLongText);
    }

    [Fact]
    public async Task SummaryText_FaelligkeitEntfernt_ZeigtWiederNichtGesetzt()
    {
        var (fixture, task) = await CreateAsync();
        using var _ = fixture;
        var due = new DueViewModel(task, fixture.TaskService, clock: _clock);
        due.Date = Picked(_today);

        due.ClearCommand.Execute(null);

        Assert.Equal(Strings.NotSet, due.SummaryText);
    }

    [Fact]
    public async Task SummaryText_OhneErinnerung_ZeigtNichtGesetzt()
    {
        var (fixture, task) = await CreateAsync();
        using var _ = fixture;

        var reminder = new ReminderViewModel(task.Id, fixture.ReminderService, hasDueDate: true, _clock);

        Assert.Equal(Strings.NotSet, reminder.SummaryText);
    }

    [Fact]
    public async Task SummaryText_SchnellwahlVorFaelligkeit_ZeigtDenFestenZeitpunkt()
    {
        var (fixture, task) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(task.Id, new DateOnly(2026, 3, 14), null, _none);
        var reminder = new ReminderViewModel(task.Id, fixture.ReminderService, hasDueDate: true, _clock);
        var offset = reminder.Offsets.First(choice => choice.Minutes == 60);
        var changed = new List<string?>();
        reminder.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        reminder.SelectedOffset = offset;

        for (var attempt = 0; attempt < 200 && reminder.SelectedOffset.Minutes is not null; attempt++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        Assert.Equal(DueTexts.Summary(new DateOnly(2026, 3, 14), new TimeOnly(8, 0), _today), reminder.SummaryText);
        Assert.Contains(nameof(ReminderViewModel.SummaryText), changed);
    }

    [Fact]
    public async Task SummaryText_FesterTag_NenntTagUndUhrzeit()
    {
        var (fixture, task) = await CreateAsync();
        using var _ = fixture;
        var reminder = new ReminderViewModel(task.Id, fixture.ReminderService, hasDueDate: false, _clock);

        reminder.RemindDate = Picked(_today.AddDays(1));
        reminder.RemindTime = new TimeSpan(8, 0, 0);

        Assert.Equal(DueTexts.Summary(_today.AddDays(1), new TimeOnly(8, 0), _today), reminder.SummaryText);
    }

    [Fact]
    public async Task SummaryText_NurTagOhneUhrzeit_ZeigtNichtGesetzt()
    {
        var (fixture, task) = await CreateAsync();
        using var _ = fixture;
        var reminder = new ReminderViewModel(task.Id, fixture.ReminderService, hasDueDate: false, _clock);

        reminder.RemindDate = Picked(_today);

        Assert.Equal(Strings.NotSet, reminder.SummaryText);
    }

    [Fact]
    public async Task SummaryText_AuswahlWirdNull_FaelltNichtUndZeigtNichtGesetzt()
    {
        var (fixture, task) = await CreateAsync();
        using var _ = fixture;
        var reminder = new ReminderViewModel(task.Id, fixture.ReminderService, hasDueDate: true, _clock);

        reminder.SelectedOffset = null!;

        Assert.Equal(Strings.NotSet, reminder.SummaryText);
        Assert.NotNull(reminder.SelectedOffset);
    }
}
