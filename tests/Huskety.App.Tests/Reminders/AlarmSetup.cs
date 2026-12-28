using Huskety.App.Application;
using Huskety.App.Application.Lists;
using Huskety.App.Application.Reminders;
using Huskety.App.Application.Tasks;
using Huskety.App.Tests.Lists;
using Huskety.App.Tests.Sync;

namespace Huskety.App.Tests.Reminders;

/// <summary>
/// Echte SQLite-Datenbank mit Use Cases, die wie in <see cref="ServiceCollectionExtensions.AddReminderAlarms"/> ueber die
/// meldenden Speicher schreiben, dazu <see cref="ReminderAlarms"/> mit Fakes fuer Alarme, Meldungen und Abgleich.
/// </summary>
internal sealed class AlarmSetup : IDisposable
{
    public static readonly DateTimeOffset Now = new(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly CancellationToken _none = CancellationToken.None;
    private readonly WriteGate _gate = new();

    private AlarmSetup(ListFixture fixture)
    {
        Fixture = fixture;
        var signal = new LocalDataSignal();
        var tasks = new SignalingTaskRepository(fixture.Tasks, signal);
        var lists = new SignalingListRepository(fixture.Lists, signal);
        Lists = new ListService(lists, tasks, _gate, fixture.Clock);
        Tasks = new TaskService(tasks, lists, _gate, fixture.Clock);
        Reminders = new ReminderService(tasks, _gate, fixture.Clock);
        var notices = new ReminderNotices(tasks, lists, Notifier);
        Alarms = new ReminderAlarms(PlannerSetup.Create(fixture), Scheduler, notices, Sync, signal, fixture.Clock);
        Actions = new ReminderActions(Tasks, Sync);
    }

    public ListFixture Fixture { get; }

    public ListService Lists { get; }

    public TaskService Tasks { get; }

    public ReminderService Reminders { get; }

    public FakeAlarmScheduler Scheduler { get; } = new();

    public FakeReminderNotifier Notifier { get; } = new();

    public FakeSyncService Sync { get; } = new();

    public ReminderAlarms Alarms { get; }

    public ReminderActions Actions { get; }

    public Guid ListId { get; private set; }

    public static async Task<AlarmSetup> CreateAsync()
    {
        var fixture = await ListFixture.CreateAsync();
        fixture.Clock.Set(Now);
        var setup = new AlarmSetup(fixture);
        setup.ListId = (await setup.Lists.CreateAsync("Liste", _none)).Id;
        return setup;
    }

    /// <summary>Legt ueber die Use Cases eine Aufgabe mit Erinnerung <paramref name="fromNow"/> nach jetzt an.</summary>
    public async Task<Guid> AddAsync(string title, TimeSpan fromNow)
    {
        var task = await Tasks.AddAsync(ListId, title, _none);
        await SetReminderAsync(task.Id, fromNow);
        return task.Id;
    }

    public Task SetReminderAsync(Guid taskId, TimeSpan fromNow)
    {
        var local = Fixture.Clock.GetUtcNow().DateTime + fromNow;
        return Reminders.SetAsync(taskId, ReminderDto.At(DateOnly.FromDateTime(local), TimeOnly.FromDateTime(local)), _none);
    }

    public void Dispose()
    {
        Alarms.Dispose();
        _gate.Dispose();
        Fixture.Dispose();
    }
}
