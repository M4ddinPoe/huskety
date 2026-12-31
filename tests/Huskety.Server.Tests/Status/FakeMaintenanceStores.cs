using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Tests.Status;

/// <summary>Speicher fuer das Aufraeumen ohne Datenbank: nichts zu tun, oder ein Fehler beim ersten Schritt.</summary>
internal sealed class FakeMaintenanceStores(bool fail) : ISyncStore, INoteVersionStore
{
    public Task<int> PurgeDeletedAsync(DateTimeOffset deletedBefore, DateTimeOffset now, int batchSize, CancellationToken cancellationToken) =>
        fail ? throw new TimeoutException("Datenbank antwortet nicht") : Task.FromResult(0);

    public Task<int> ExpireAsync(DateTimeOffset keptBefore, DateTimeOffset now, int batchSize, CancellationToken cancellationToken) =>
        Task.FromResult(0);

    public Task<int> PruneTombstonesAsync(DateTimeOffset removedBefore, int batchSize, CancellationToken cancellationToken) =>
        Task.FromResult(0);

    public Task<int> ForgetChangesAsync(DateTimeOffset appliedBefore, CancellationToken cancellationToken) => Task.FromResult(0);

    public Task<ISyncTransaction> BeginAsync(Guid ownerId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<IReadOnlyDictionary<Guid, DateTimeOffset?>> KnownChangesAsync(
        Guid ownerId, IReadOnlyCollection<Guid> changeIds, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<IReadOnlySet<(Guid Id, string Kind)>> PurgedAsync(
        Guid ownerId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) => throw new NotSupportedException();

    public void Add(AppliedChange change) => throw new NotSupportedException();

    public void Add(Tombstone tombstone) => throw new NotSupportedException();

    public Task SaveAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<long> PrunedUpToAsync(Guid ownerId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<IReadOnlyList<SyncEntry>> EntriesAfterAsync(Guid ownerId, long cursor, int take, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<NoteVersion>> ListAsync(Guid ownerId, Guid taskId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<NoteVersion?> FindAsync(Guid ownerId, Guid taskId, Guid versionId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public void Remove(NoteVersion version) => throw new NotSupportedException();
}
