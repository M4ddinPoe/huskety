using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class ListStore(HusketyDbContext db) : TodoStore<StoredList>(db), IListStore
{
    public async Task<IReadOnlyList<StoredList>> InFolderAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken) =>
        await Db.Lists
            .Where(list => list.OwnerId == ownerId && list.FolderId.Value == folderId)
            .ToListAsync(cancellationToken);

    protected override IQueryable<StoredList> Alive(Guid ownerId) =>
        Db.Lists.Where(list => list.OwnerId == ownerId && !list.Deleted.Value);
}
