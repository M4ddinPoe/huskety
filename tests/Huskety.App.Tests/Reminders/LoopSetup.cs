using Huskety.App.Application.Reminders;
using Huskety.App.Infrastructure.Persistence;
using Huskety.App.Tests.Lists;

namespace Huskety.App.Tests.Reminders;

/// <summary>
/// Echte SQLite-Datenbank mit <see cref="DesktopReminderLoop"/>, echtem Speicher fuer gemeldete Erinnerungen und einem Fake fuer
/// die Meldungen. Die App startet um <see cref="StartedAt"/> (UTC, Zeitzone UTC).
/// </summary>
internal sealed class LoopSetup : IDisposable
{
    public static readonly DateTimeOffset StartedAt = new(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly CancellationToken _none = CancellationToken.None;
    private readonly List<DesktopReminderLoop> _loops = [];

    private LoopSetup(ListFixture fixture)
    {
        Fixture = fixture;
        Clock = new LoopClock(fixture.Clock);
        Store = new SqliteShownReminderStore(fixture.Connections);
        Loop = NewLoop();
    }

    public ListFixture Fixture { get; }

    public LoopClock Clock { get; }

    public SqliteShownReminderStore Store { get; }

    public FakeReminderNotifier Notifier { get; } = new();

    public DesktopReminderLoop Loop { get; }

    public Guid ListId { get; private set; }

    public static async Task<LoopSetup> CreateAsync()
    {
        var fixture = await ListFixture.CreateAsync();
        fixture.Clock.Set(StartedAt);
        var setup = new LoopSetup(fixture);
        setup.ListId = (await fixture.Service.CreateAsync("Liste", _none)).Id;
        return setup;
    }

    /// <summary>Eine weitere Schleife mit demselben Start und Speicher, wie nach dem Neuaufbau der Dienste.</summary>
    public DesktopReminderLoop NewLoop()
    {
        var notices = new ReminderNotices(Fixture.Tasks, Fixture.Lists, Notifier);
        var loop = new DesktopReminderLoop(PlannerSetup.Create(Fixture), notices, Store, new DesktopReminderStart(StartedAt), Clock);
        _loops.Add(loop);
        return loop;
    }

    /// <summary>Die verpassten Erinnerungen vor dem Start (US-502b) mit demselben Start und Speicher.</summary>
    public MissedReminders NewMissed() =>
        new(PlannerSetup.Create(Fixture), new ReminderNoticeLookup(Fixture.Tasks, Fixture.Lists), Store, new DesktopReminderStart(StartedAt), Clock);

    /// <summary>Legt eine Aufgabe mit Erinnerung zur Wanduhrzeit Start plus <paramref name="fromStart"/> an.</summary>
    public async Task<Guid> AddAsync(string title, TimeSpan fromStart)
    {
        var task = await Fixture.TaskService.AddAsync(ListId, title, _none);
        await SetReminderAsync(task.Id, fromStart);
        return task.Id;
    }

    public Task SetReminderAsync(Guid taskId, TimeSpan fromStart)
    {
        var local = StartedAt.DateTime + fromStart;
        return Fixture.ReminderService.SetAsync(
            taskId, ReminderDto.At(DateOnly.FromDateTime(local), TimeOnly.FromDateTime(local)), _none);
    }

    public void Advance(TimeSpan span) => Fixture.Clock.Advance(span);

    public IReadOnlyList<string> NotifiedTitles() => Notifier.Notified.Select(notice => notice.Title).ToList();

    public void Dispose()
    {
        foreach (var loop in _loops)
        {
            loop.Dispose();
        }

        Fixture.Dispose();
    }
}
