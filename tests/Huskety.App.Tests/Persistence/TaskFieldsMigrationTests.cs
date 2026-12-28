using Huskety.App.Infrastructure.Persistence;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Persistence;

/// <summary>Die Migration, die Notiz und Erinnerung als Felder in die Aufgabe uebertraegt (Schema vor und nach dem Skript).</summary>
public sealed class TaskFieldsMigrationTests : IDisposable
{
    private const int _scriptsBefore = 7;

    private readonly TestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task MigrateAsync_AktiveNotiz_WirdFeldDerAufgabeMitZeitstempelDerNotiz()
    {
        var taskId = await PrepareTaskAsync(null, null);
        await ExecuteAsync($"INSERT INTO Notes VALUES ('{Guid.NewGuid()}', 1, '{taskId}', 'Bio kaufen', 500, 0, 600)");

        var task = await MigrateAndLoadAsync(taskId);

        Assert.Equal("Bio kaufen", task.Note.Value);
        Assert.Equal(new DateTimeOffset(600, TimeSpan.Zero), task.Note.UpdatedAt);
    }

    [Fact]
    public async Task MigrateAsync_GeloeschteNotiz_WirdLeerMitZeitpunktDesLoeschens()
    {
        var taskId = await PrepareTaskAsync(null, null);
        await ExecuteAsync($"INSERT INTO Notes VALUES ('{Guid.NewGuid()}', 1, '{taskId}', 'Alt', 500, 1, 900)");

        var task = await MigrateAndLoadAsync(taskId);

        Assert.Equal(string.Empty, task.Note.Value);
        Assert.Equal(new DateTimeOffset(900, TimeSpan.Zero), task.Note.UpdatedAt);
    }

    [Fact]
    public async Task MigrateAsync_AktiveUndGeloeschteNotiz_BehaeltDieAktive()
    {
        var taskId = await PrepareTaskAsync(null, null);
        await ExecuteAsync($"INSERT INTO Notes VALUES ('{Guid.NewGuid()}', 1, '{taskId}', 'Neu', 800, 0, 100)");
        await ExecuteAsync($"INSERT INTO Notes VALUES ('{Guid.NewGuid()}', 1, '{taskId}', 'Alt', 500, 1, 900)");

        var task = await MigrateAndLoadAsync(taskId);

        Assert.Equal("Neu", task.Note.Value);
    }

    [Fact]
    public async Task MigrateAsync_MehrereGeloeschteNotizen_TraegtDenZuletztGeloeschtenZeitpunkt()
    {
        var taskId = await PrepareTaskAsync(null, null);
        await ExecuteAsync($"INSERT INTO Notes VALUES ('{Guid.NewGuid()}', 1, '{taskId}', 'A', 500, 1, 900)");
        await ExecuteAsync($"INSERT INTO Notes VALUES ('{Guid.NewGuid()}', 2, '{taskId}', 'B', 600, 1, 700)");

        var task = await MigrateAndLoadAsync(taskId);

        Assert.Equal(string.Empty, task.Note.Value);
        Assert.Equal(new DateTimeOffset(900, TimeSpan.Zero), task.Note.UpdatedAt);
    }

    [Fact]
    public async Task MigrateAsync_MehrereAktiveNotizen_WerdenInErstellreihenfolgeMitLeerzeileVerbunden()
    {
        var taskId = await PrepareTaskAsync(null, null);
        await ExecuteAsync($"INSERT INTO Notes VALUES ('{Guid.NewGuid()}', 20, '{taskId}', 'Zweite', 800, 0, 100)");
        await ExecuteAsync($"INSERT INTO Notes VALUES ('{Guid.NewGuid()}', 10, '{taskId}', 'Erste', 500, 0, 100)");

        var task = await MigrateAndLoadAsync(taskId);

        Assert.Equal("Erste\n\nZweite", task.Note.Value);
        Assert.Equal(new DateTimeOffset(800, TimeSpan.Zero), task.Note.UpdatedAt);
    }

    [Fact]
    public async Task MigrateAsync_MehrereAktiveErinnerungen_BehaeltDieNaechsteZukuenftige()
    {
        var taskId = await PrepareTaskAsync(null, null);
        await DropActiveReminderIndexAsync();
        await InsertReminderAsync(taskId, deleted: false, "'2020-01-01', '09:00:00', NULL");
        await InsertReminderAsync(taskId, deleted: false, "'2098-05-01', '09:00:00', NULL");
        await InsertReminderAsync(taskId, deleted: false, "'2099-05-01', '09:00:00', NULL");

        var task = await MigrateAndLoadAsync(taskId);

        Assert.Equal(new DateTime(2098, 5, 1, 9, 0, 0), task.ReminderAt.Value);
    }

    [Fact]
    public async Task MigrateAsync_MehrereAktiveErinnerungenAlleVergangen_BehaeltDieZuletztFaellige()
    {
        var taskId = await PrepareTaskAsync(null, null);
        await DropActiveReminderIndexAsync();
        await InsertReminderAsync(taskId, deleted: false, "'2020-01-01', '09:00:00', NULL");
        await InsertReminderAsync(taskId, deleted: false, "'2021-01-01', '09:00:00', NULL");

        var task = await MigrateAndLoadAsync(taskId);

        Assert.Equal(new DateTime(2021, 1, 1, 9, 0, 0), task.ReminderAt.Value);
    }

    [Fact]
    public async Task MigrateAsync_AktiveUndGeloeschteErinnerung_BehaeltDieAktive()
    {
        var taskId = await PrepareTaskAsync(null, null);
        await InsertReminderAsync(taskId, deleted: false, "'2099-05-01', '09:00:00', NULL");
        await InsertReminderAsync(taskId, deleted: true, "'2098-01-01', '09:00:00', NULL");

        var task = await MigrateAndLoadAsync(taskId);

        Assert.Equal(new DateTime(2099, 5, 1, 9, 0, 0), task.ReminderAt.Value);
    }

    [Fact]
    public async Task MigrateAsync_AufgabeOhneNotizUndErinnerung_BekommtErstellzeitAlsStempel()
    {
        var taskId = await PrepareTaskAsync(null, null);

        var task = await MigrateAndLoadAsync(taskId);

        Assert.Equal(string.Empty, task.Note.Value);
        Assert.Null(task.ReminderAt.Value);
        Assert.Equal(new DateTimeOffset(42, TimeSpan.Zero), task.Note.UpdatedAt);
        Assert.Equal(new DateTimeOffset(42, TimeSpan.Zero), task.ReminderAt.UpdatedAt);
    }

    [Fact]
    public async Task MigrateAsync_FesteErinnerung_WirdFesterZeitpunkt()
    {
        var taskId = await PrepareTaskAsync(null, null);
        await InsertReminderAsync(taskId, deleted: false, "'2026-03-14', '09:30:00', NULL");

        var task = await MigrateAndLoadAsync(taskId);

        Assert.Equal(new DateTime(2026, 3, 14, 9, 30, 0), task.ReminderAt.Value);
        Assert.Equal(new DateTimeOffset(700, TimeSpan.Zero), task.ReminderAt.UpdatedAt);
    }

    [Fact]
    public async Task MigrateAsync_ErinnerungVorFaelligkeitMitUhrzeit_WirdZurFaelligkeitAbgezogen()
    {
        var taskId = await PrepareTaskAsync("2026-03-14", "10:00:00");
        await InsertReminderAsync(taskId, deleted: false, "NULL, NULL, 90");

        var task = await MigrateAndLoadAsync(taskId);

        Assert.Equal(new DateTime(2026, 3, 14, 8, 30, 0), task.ReminderAt.Value);
    }

    [Fact]
    public async Task MigrateAsync_ErinnerungVorFaelligkeitOhneUhrzeit_RechnetVonNeunUhrAus()
    {
        var taskId = await PrepareTaskAsync("2026-03-14", null);
        await InsertReminderAsync(taskId, deleted: false, "NULL, NULL, 1440");

        var task = await MigrateAndLoadAsync(taskId);

        Assert.Equal(new DateTime(2026, 3, 13, 9, 0, 0), task.ReminderAt.Value);
    }

    [Fact]
    public async Task MigrateAsync_GeloeschteErinnerung_WirdLeer()
    {
        var taskId = await PrepareTaskAsync(null, null);
        await InsertReminderAsync(taskId, deleted: true, "'2026-03-14', '09:30:00', NULL");

        var task = await MigrateAndLoadAsync(taskId);

        Assert.Null(task.ReminderAt.Value);
        Assert.Equal(new DateTimeOffset(800, TimeSpan.Zero), task.ReminderAt.UpdatedAt);
    }

    [Fact]
    public async Task MigrateAsync_BestehendeWerte_GeltenAlsEigenesGeraet()
    {
        var taskId = await PrepareTaskAsync(null, null);

        var task = await MigrateAndLoadAsync(taskId);

        Assert.Equal(Guid.Empty, task.Title.DeviceId);
        Assert.Equal(Guid.Empty, task.Note.DeviceId);
    }

    private async Task<Guid> PrepareTaskAsync(string? dueDate, string? dueTime)
    {
        await _database.Migrator(SchemaScripts.All.Take(_scriptsBefore).ToList()).MigrateAsync(CancellationToken.None);
        var id = Guid.NewGuid();
        await ExecuteAsync(
            "INSERT INTO TodoTasks (Id, CreatedAt, ListId, Title, TitleUpdatedAt, Completed, CompletedUpdatedAt, RepeatInterval, "
            + "RepeatUnit, RepeatWeekdays, RepeatUpdatedAt, SortOrder, SortOrderUpdatedAt, Deleted, DeletedUpdatedAt, ListIdUpdatedAt) "
            + $"VALUES ('{id}', 42, '{Guid.NewGuid()}', 'A', 1, 0, 1, 0, 0, 0, 1, 0, 1, 0, 1, 1)");
        if (dueDate is not null)
        {
            var time = dueTime is null ? "NULL" : $"'{dueTime}'";
            await ExecuteAsync($"UPDATE TodoTasks SET DueDate = '{dueDate}', DueTime = {time} WHERE Id = '{id}'");
        }

        return id;
    }

    private Task InsertReminderAsync(Guid taskId, bool deleted, string trigger) => ExecuteAsync(
        "INSERT INTO Reminders (Id, CreatedAt, TaskId, Deleted, DeletedUpdatedAt, TriggerDate, TriggerTime, TriggerMinutesBefore, TriggerUpdatedAt) "
        + $"VALUES ('{Guid.NewGuid()}', 1, '{taskId}', {(deleted ? 1 : 0)}, {(deleted ? 800 : 5)}, {trigger}, 700)");

    private Task DropActiveReminderIndexAsync() => ExecuteAsync("DROP INDEX UX_Reminders_TaskId_Active");

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = await _database.Connections.OpenAsync(CancellationToken.None);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(CancellationToken.None);
    }

    private async Task<TodoTask> MigrateAndLoadAsync(Guid taskId)
    {
        await _database.Migrator().MigrateAsync(CancellationToken.None);
        return await new SqliteTaskRepository(_database.Connections).FindAsync(taskId, CancellationToken.None)
            ?? throw new InvalidOperationException();
    }
}
