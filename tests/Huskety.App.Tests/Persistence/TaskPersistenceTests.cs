using Huskety.App.Infrastructure.Persistence;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Persistence;

public sealed class TaskPersistenceTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly TestClock _clock = new();

    public void Dispose() => _database.Dispose();

    private async Task<SqliteTaskRepository> OpenRepositoryAsync()
    {
        await _database.Migrator().MigrateAsync(CancellationToken.None);
        return new SqliteTaskRepository(_database.Connections);
    }

    [Fact]
    public async Task SaveAsync_AufgabeMitAllenFeldern_WirdUnveraendertGelesen()
    {
        var repository = await OpenRepositoryAsync();
        var due = _clock.GetUtcNow().AddDays(3);
        var repeat = new Recurrence(2, RecurrenceUnit.Week, 0b0101010, due.AddYears(1));
        var task = TodoTask.Create(Guid.NewGuid(), "Milch", 7, _clock)
            .SetDue(new DateOnly(2026, 3, 14), new TimeOnly(9, 0), _clock.GetUtcNow().AddMinutes(1))
            .SetRepeat(repeat, _clock.GetUtcNow().AddMinutes(2))
            .SetNote("**Bio** kaufen", _clock.GetUtcNow().AddMinutes(3))
            .SetReminder(new DateTime(2026, 3, 14, 8, 45, 0), _clock.GetUtcNow().AddMinutes(4));

        await repository.SaveAsync(task, CancellationToken.None);
        var loaded = await repository.FindAsync(task.Id, CancellationToken.None);

        Assert.Equal(task, loaded);
    }

    [Fact]
    public async Task SaveAsync_NotizUndErinnerungEntfernt_WirdAlsLeerGelesen()
    {
        var repository = await OpenRepositoryAsync();
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, _clock)
            .SetNote("Text", _clock.GetUtcNow().AddMinutes(1))
            .SetReminder(new DateTime(2026, 3, 14, 8, 45, 0), _clock.GetUtcNow().AddMinutes(1))
            .SetNote(string.Empty, _clock.GetUtcNow().AddMinutes(2))
            .SetReminder(null, _clock.GetUtcNow().AddMinutes(2));

        await repository.SaveAsync(task, CancellationToken.None);
        var loaded = await repository.FindAsync(task.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(string.Empty, loaded.Note.Value);
        Assert.Null(loaded.ReminderAt.Value);
        Assert.Equal(_clock.GetUtcNow().AddMinutes(2), loaded.Note.UpdatedAt);
    }

    [Fact]
    public async Task SaveAsync_GeraeteIdJeFeld_BleibtErhaltenUndLeerBedeutetDiesesGeraet()
    {
        var repository = await OpenRepositoryAsync();
        var device = Guid.NewGuid();
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, _clock);
        task = task with { Title = new("Fremd", _clock.GetUtcNow().AddMinutes(1), device), Note = new("Text", _clock.GetUtcNow(), device) };

        await repository.SaveAsync(task, CancellationToken.None);
        var loaded = await repository.FindAsync(task.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(device, loaded.Title.DeviceId);
        Assert.Equal(device, loaded.Note.DeviceId);
        Assert.Equal(Guid.Empty, loaded.Completed.DeviceId);
    }

    [Fact]
    public async Task SaveAsync_FaelligkeitNurMitTag_BleibtOhneUhrzeit()
    {
        var repository = await OpenRepositoryAsync();
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, _clock)
            .SetDue(new DateOnly(2026, 3, 14), null, _clock.GetUtcNow().AddMinutes(1));

        await repository.SaveAsync(task, CancellationToken.None);
        var loaded = await repository.FindAsync(task.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(new DateOnly(2026, 3, 14), loaded.DueDate.Value);
        Assert.Null(loaded.DueTime.Value);
    }

    [Fact]
    public async Task SaveAsync_FaelligkeitMitUhrzeit_SpeichertWanduhrzeitOhneZeitzone()
    {
        var repository = await OpenRepositoryAsync();
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, _clock)
            .SetDue(new DateOnly(2026, 3, 14), new TimeOnly(9, 0), _clock.GetUtcNow().AddMinutes(1));

        await repository.SaveAsync(task, CancellationToken.None);
        var loaded = await repository.FindAsync(task.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(new TimeOnly(9, 0), loaded.DueTime.Value);
    }

    [Fact]
    public async Task SaveAsync_SubMillisekundenTicks_GehenNichtVerloren()
    {
        var repository = await OpenRepositoryAsync();
        var first = _clock.GetUtcNow().AddTicks(1);
        var second = first.AddTicks(1);
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, _clock).Rename("B", first).SetCompleted(true, second);

        await repository.SaveAsync(task, CancellationToken.None);
        var loaded = await repository.FindAsync(task.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(first.UtcTicks, loaded.Title.UpdatedAt.UtcTicks);
        Assert.Equal(second.UtcTicks, loaded.Completed.UpdatedAt.UtcTicks);
        Assert.NotEqual(loaded.Title.UpdatedAt, loaded.Completed.UpdatedAt);
    }

    [Fact]
    public async Task SaveAsync_NichtUtcOffset_BehaeltDenZeitpunkt()
    {
        var repository = await OpenRepositoryAsync();
        var local = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.FromHours(5.5)).AddTicks(7);
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, _clock).Rename("B", local);

        await repository.SaveAsync(task, CancellationToken.None);
        var loaded = await repository.FindAsync(task.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(local.UtcTicks, loaded.Title.UpdatedAt.UtcTicks);
    }

    [Fact]
    public async Task SaveAsync_ZweiMalGleicheKennung_UeberschreibtStattDoppeltAnzulegen()
    {
        var repository = await OpenRepositoryAsync();
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, _clock);
        await repository.SaveAsync(task, CancellationToken.None);

        await repository.SaveAsync(task.Rename("B", _clock.GetUtcNow().AddSeconds(1)), CancellationToken.None);
        var all = await repository.ListAsync(CancellationToken.None);

        var single = Assert.Single(all);
        Assert.Equal("B", single.Title.Value);
    }

    [Fact]
    public async Task SaveAsync_GeloeschteAufgabe_BleibtAlsMarkierungErhalten()
    {
        var repository = await OpenRepositoryAsync();
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, _clock);
        var deletedAt = _clock.GetUtcNow().AddMinutes(1);
        await repository.SaveAsync(task.MarkDeleted(deletedAt), CancellationToken.None);

        var loaded = await repository.FindAsync(task.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.True(loaded.Deleted.Value);
        Assert.Equal(deletedAt, loaded.Deleted.UpdatedAt);
    }

    [Fact]
    public async Task SaveAsync_FeldZeitstempel_WerdenJeFeldGespeichert()
    {
        var repository = await OpenRepositoryAsync();
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, _clock);
        var later = _clock.GetUtcNow().AddHours(1);
        await repository.SaveAsync(task.SetCompleted(true, later), CancellationToken.None);

        var loaded = await repository.FindAsync(task.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(later, loaded.Completed.UpdatedAt);
        Assert.Equal(task.Title.UpdatedAt, loaded.Title.UpdatedAt);
    }

    [Fact]
    public async Task FindAsync_UnbekannteKennung_LiefertNull()
    {
        var repository = await OpenRepositoryAsync();

        Assert.Null(await repository.FindAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task ListAsync_NachNeustart_ZeigtGespeicherteDaten()
    {
        var first = await OpenRepositoryAsync();
        var task = TodoTask.Create(Guid.NewGuid(), "Bleibt", 0, _clock);
        await first.SaveAsync(task, CancellationToken.None);

        var restarted = await OpenRepositoryAsync();
        var all = await restarted.ListAsync(CancellationToken.None);

        Assert.Equal(task, Assert.Single(all));
    }
}
