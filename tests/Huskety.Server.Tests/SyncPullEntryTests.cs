using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Sync;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Tests;

public sealed class SyncPullEntryTests
{
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private static readonly Actor _actor = new(Guid.NewGuid(), "geraet-a");

    [Fact]
    public async Task Pull_EintragOhneInhaltZwischenAbfragenEntfernt_BleibtInDerSeiteOhneAenderungen()
    {
        var task = StoredTask.Create(Guid.NewGuid(), _actor.UserId, "Bleibt", new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero), "geraet-a");
        var store = new FakeSyncStore([new SyncEntry(1, null), new SyncEntry(2, task), new SyncEntry(3, null)]);
        var useCase = new SyncUseCase(null!, null!, null!, store, TimeProvider.System);

        var page = (await useCase.PullAsync(_actor, null, 2, _ct)).Value!;

        Assert.All(page.Changes, change => Assert.Equal(task.Id, change.Id));
        Assert.NotEmpty(page.Changes);
        Assert.Equal(2, page.NextCursor);
        Assert.True(page.HasMore);
        Assert.False(page.Reset);
    }

    [Fact]
    public async Task Pull_NurEintraegeOhneInhalt_RueckenDenCursorWeiterUndLiefernNichts()
    {
        var store = new FakeSyncStore([new SyncEntry(5, null), new SyncEntry(6, null)]);
        var useCase = new SyncUseCase(null!, null!, null!, store, TimeProvider.System);

        var page = (await useCase.PullAsync(_actor, null, 10, _ct)).Value!;

        Assert.Empty(page.Changes);
        Assert.Equal(6, page.NextCursor);
        Assert.False(page.HasMore);
    }

    private sealed class FakeSyncStore(IReadOnlyList<SyncEntry> entries) : ISyncStore
    {
        public Task<long> PrunedUpToAsync(Guid ownerId, CancellationToken cancellationToken) => Task.FromResult(0L);

        public Task<IReadOnlyList<SyncEntry>> EntriesAfterAsync(Guid ownerId, long cursor, int take, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<SyncEntry>>(entries.Where(entry => entry.Number > cursor).Take(take).ToList());

        public Task<ISyncTransaction> BeginAsync(Guid ownerId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyDictionary<Guid, DateTimeOffset?>> KnownChangesAsync(Guid ownerId, IReadOnlyCollection<Guid> changeIds, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlySet<(Guid Id, string Kind)>> PurgedAsync(
            Guid ownerId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) => throw new NotSupportedException();

        public void Add(AppliedChange change) => throw new NotSupportedException();

        public void Add(Tombstone tombstone) => throw new NotSupportedException();

        public Task SaveAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<int> PurgeDeletedAsync(DateTimeOffset deletedBefore, DateTimeOffset now, int batchSize, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<int> PruneTombstonesAsync(DateTimeOffset removedBefore, int batchSize, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<int> ForgetChangesAsync(DateTimeOffset appliedBefore, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
