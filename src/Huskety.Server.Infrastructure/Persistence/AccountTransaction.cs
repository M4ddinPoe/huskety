using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

/// <summary>Transaktion mit Advisory Lock: Aenderungen an Konten laufen auf dem ganzen Server nacheinander.</summary>
internal sealed class AccountTransaction(HusketyDbContext db) : IAccountTransaction
{
    private const long _accountsLockKey = 0x4855534B45545933; // "HUSKETY3"

    public async Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({_accountsLockKey})", cancellationToken);
        var result = await work();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
