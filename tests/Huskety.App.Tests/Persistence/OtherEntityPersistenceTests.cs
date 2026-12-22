using Huskety.App.Infrastructure.Persistence;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Persistence;

public sealed class OtherEntityPersistenceTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly TestClock _clock = new();

    public void Dispose() => _database.Dispose();

    private async Task MigrateAsync() => await _database.Migrator().MigrateAsync(CancellationToken.None);

    [Fact]
    public async Task SaveAsync_Liste_WirdUnveraendertGelesen()
    {
        await MigrateAsync();
        var repository = new SqliteTodoListRepository(_database.Connections);
        var list = TodoList.Create("Einkauf", 3, _clock);

        await repository.SaveAsync(list, CancellationToken.None);

        Assert.Equal(list, await repository.FindAsync(list.Id, CancellationToken.None));
    }

    [Fact]
    public async Task SaveAsync_ListeMitFarbeUndSymbol_WirdUnveraendertGelesen()
    {
        await MigrateAsync();
        var repository = new SqliteTodoListRepository(_database.Connections);
        var list = TodoList.Create("Haus", 1, "#3B7DD8", "House", _clock).Recolor("#8A5CD1", _clock.GetUtcNow().AddMinutes(1));

        await repository.SaveAsync(list, CancellationToken.None);

        Assert.Equal(list, await repository.FindAsync(list.Id, CancellationToken.None));
    }

    [Fact]
    public async Task SaveAsync_Teilschritt_WirdUnveraendertGelesen()
    {
        await MigrateAsync();
        var repository = new SqliteStepRepository(_database.Connections);
        var step = TaskStep.Create(Guid.NewGuid(), "Eier", 1, _clock);

        await repository.SaveAsync(step, CancellationToken.None);

        Assert.Equal(step, await repository.FindAsync(step.Id, CancellationToken.None));
    }

    [Fact]
    public async Task SaveAsync_Notiz_WirdUnveraendertGelesen()
    {
        await MigrateAsync();
        var repository = new SqliteNoteRepository(_database.Connections);
        var note = Note.Create(Guid.NewGuid(), "Bio kaufen", _clock);

        await repository.SaveAsync(note, CancellationToken.None);

        Assert.Equal(note, await repository.FindAsync(note.Id, CancellationToken.None));
    }

    [Fact]
    public async Task SaveAsync_Erinnerung_WirdUnveraendertGelesen()
    {
        await MigrateAsync();
        var repository = new SqliteReminderRepository(_database.Connections);
        var reminder = Reminder.Create(Guid.NewGuid(), ReminderTrigger.At(new DateOnly(2026, 3, 14), new TimeOnly(9, 0)), _clock);

        await repository.SaveAsync(reminder, CancellationToken.None);

        Assert.Equal(reminder, await repository.FindAsync(reminder.Id, CancellationToken.None));
    }

    [Fact]
    public async Task SaveAsync_ErinnerungVorFaelligkeit_WirdUnveraendertGelesen()
    {
        await MigrateAsync();
        var repository = new SqliteReminderRepository(_database.Connections);
        var reminder = Reminder.Create(Guid.NewGuid(), ReminderTrigger.Before(15), _clock);

        await repository.SaveAsync(reminder, CancellationToken.None);

        Assert.Equal(reminder, await repository.FindAsync(reminder.Id, CancellationToken.None));
    }

    [Fact]
    public async Task SaveAsync_ZweiAktiveErinnerungenZurSelbenAufgabe_WirdAbgewiesen()
    {
        await MigrateAsync();
        var repository = new SqliteReminderRepository(_database.Connections);
        var taskId = Guid.NewGuid();
        await repository.SaveAsync(Reminder.Create(taskId, ReminderTrigger.Before(5), _clock), CancellationToken.None);

        var second = Reminder.Create(taskId, ReminderTrigger.Before(10), _clock);

        await Assert.ThrowsAnyAsync<Exception>(() => repository.SaveAsync(second, CancellationToken.None));
    }

    [Fact]
    public async Task SaveAsync_Listenmitglied_WirdUnveraendertGelesen()
    {
        await MigrateAsync();
        var repository = new SqliteListMemberRepository(_database.Connections);
        var member = ListMember.Create(Guid.NewGuid(), LocalUser.Id, ListRole.Owner, _clock);

        await repository.SaveAsync(member, CancellationToken.None);

        Assert.Equal(member, await repository.FindAsync(member.Id, CancellationToken.None));
    }
}
