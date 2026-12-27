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
    public async Task SaveAsync_Ordner_BehaeltGeraeteIdJeFeld()
    {
        await MigrateAsync();
        var repository = new SqliteFolderRepository(_database.Connections);
        var device = Guid.NewGuid();
        var folder = Folder.Create("Arbeit", 1, _clock) with { Title = new("Fremd", _clock.GetUtcNow(), device) };

        await repository.SaveAsync(folder, CancellationToken.None);
        var loaded = await repository.FindAsync(folder.Id, CancellationToken.None);

        Assert.Equal(folder, loaded);
        Assert.Equal(device, loaded!.Title.DeviceId);
        Assert.Equal(Guid.Empty, loaded.SortOrder.DeviceId);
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
