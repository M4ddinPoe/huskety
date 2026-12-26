using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore.Storage;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class SyncTransaction(IDbContextTransaction transaction) : ISyncTransaction
{
    public Task CommitAsync(CancellationToken cancellationToken) => transaction.CommitAsync(cancellationToken);

    public ValueTask DisposeAsync() => transaction.DisposeAsync();
}
