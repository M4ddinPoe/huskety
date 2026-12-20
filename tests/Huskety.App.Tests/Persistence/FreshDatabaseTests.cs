using Huskety.App.Infrastructure;
using Huskety.Domain.Todos;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Tests.Persistence;

public sealed class FreshDatabaseTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly TestClock _clock = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task ListAsync_FrischeDatenbankOhneMigrationsAufruf_MigriertVorErstemZugriff()
    {
        await using var provider = BuildProvider();
        var repository = provider.GetRequiredService<Huskety.App.Application.Abstractions.ITaskRepository>();

        var all = await repository.ListAsync(CancellationToken.None);

        Assert.Empty(all);
    }

    [Fact]
    public async Task SaveAsync_FrischeDatenbankOhneMigrationsAufruf_SpeichertAufgabe()
    {
        await using var provider = BuildProvider();
        var repository = provider.GetRequiredService<Huskety.App.Application.Abstractions.ITaskRepository>();
        var task = TodoTask.Create(Guid.NewGuid(), "Milch", 0, _clock);

        await repository.SaveAsync(task, CancellationToken.None);

        Assert.Equal(task, await repository.FindAsync(task.Id, CancellationToken.None));
    }

    private ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Huskety.App.Application.Abstractions.IDatabasePathProvider>(_database);
        services.AddAppInfrastructure();
        return services.BuildServiceProvider();
    }
}
