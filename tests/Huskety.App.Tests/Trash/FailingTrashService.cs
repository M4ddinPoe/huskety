using Huskety.App.Application.Trash;

namespace Huskety.App.Tests.Trash;

/// <summary>Papierkorb-Dienst, dessen Aufrufe alle scheitern.</summary>
internal sealed class FailingTrashService : ITrashService
{
    public Task<TrashDto> GetTrashAsync(CancellationToken cancellationToken) => throw new InvalidOperationException("Test");

    public Task RestoreTaskAsync(Guid id, CancellationToken cancellationToken) => throw new InvalidOperationException("Test");

    public Task RestoreListAsync(Guid id, CancellationToken cancellationToken) => throw new InvalidOperationException("Test");

    public Task DeleteTaskPermanentlyAsync(Guid id, CancellationToken cancellationToken) => throw new InvalidOperationException("Test");

    public Task DeleteListPermanentlyAsync(Guid id, CancellationToken cancellationToken) => throw new InvalidOperationException("Test");

    public Task EmptyAsync(CancellationToken cancellationToken) => throw new InvalidOperationException("Test");

    public Task<int> PurgeExpiredAsync(CancellationToken cancellationToken) => throw new InvalidOperationException("Test");
}
