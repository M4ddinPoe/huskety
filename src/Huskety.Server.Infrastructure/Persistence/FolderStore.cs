using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class FolderStore(HusketyDbContext db) : TodoStore<StoredFolder>(db), IFolderStore
{
    protected override IQueryable<StoredFolder> Alive(Guid ownerId) =>
        Db.Folders.Where(folder => folder.OwnerId == ownerId && !folder.Deleted.Value);
}
