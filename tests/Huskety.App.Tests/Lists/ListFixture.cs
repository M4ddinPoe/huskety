using Huskety.App.Application;
using Huskety.App.Application.Lists;
using Huskety.App.Application.Notes;
using Huskety.App.Application.Reminders;
using Huskety.App.Application.Tasks;
using Huskety.App.Application.Trash;
using Huskety.App.Infrastructure.Persistence;
using Huskety.App.Tests.Persistence;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Lists;

/// <summary>Echte SQLite-Datenbank mit Listen-Use-Cases; wird nach dem Test geloescht.</summary>
internal sealed class ListFixture : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly WriteGate _gate = new();

    private ListFixture()
    {
        Clock = new TestClock();
        Lists = new SqliteTodoListRepository(_database.Connections);
        Tasks = new SqliteTaskRepository(_database.Connections);
        Service = new ListService(Lists, Tasks, _gate, Clock);
        Notes = new SqliteNoteRepository(_database.Connections);
        Reminders = new SqliteReminderRepository(_database.Connections);
        TaskService = new TaskService(Tasks, Lists, Notes, Reminders, _gate, Clock);
        NoteService = new NoteService(Notes, Tasks, _gate, Clock);
        ReminderService = new ReminderService(Reminders, Tasks, _gate, Clock);
        FolderRepository = new SqliteFolderRepository(_database.Connections);
        Folders = new FolderService(FolderRepository, Lists, Clock);
        Steps = new SqliteStepRepository(_database.Connections);
        Trash = new TrashService(
            Tasks, Lists, FolderRepository, new TrashPurger(Tasks, Lists, Notes, Steps, Reminders, Clock), _gate, Clock);
    }

    public SqliteStepRepository Steps { get; }

    public TrashService Trash { get; }

    public TestClock Clock { get; }

    public SqliteTodoListRepository Lists { get; }

    public SqliteTaskRepository Tasks { get; }

    public ListService Service { get; }

    public TaskService TaskService { get; }

    public SqliteNoteRepository Notes { get; }

    public NoteService NoteService { get; }

    public SqliteReminderRepository Reminders { get; }

    public ReminderService ReminderService { get; }

    public SqliteFolderRepository FolderRepository { get; }

    public FolderService Folders { get; }

    public static async Task<ListFixture> CreateAsync()
    {
        var fixture = new ListFixture();
        await fixture._database.Migrator().MigrateAsync(CancellationToken.None);
        return fixture;
    }

    /// <summary>Alle Listen ausser dem Eingang, der immer vorhanden ist.</summary>
    public async Task<IReadOnlyList<ListDto>> UserListsAsync() =>
        (await Service.GetListsAsync(CancellationToken.None)).Where(list => !list.IsInbox).ToList();

    public async Task<TodoTask> AddTaskAsync(Guid listId)
    {
        var task = TodoTask.Create(listId, "Aufgabe", 0, Clock);
        await Tasks.SaveAsync(task, CancellationToken.None);
        return task;
    }

    public void Dispose()
    {
        _gate.Dispose();
        _database.Dispose();
    }
}
