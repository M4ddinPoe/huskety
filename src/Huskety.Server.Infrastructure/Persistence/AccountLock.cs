using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

/// <summary>
/// Sperrt die Zeile eines Kontos bis zum Ende der Transaktion. Wer auch die Id-Vergabe sperrt (<see cref="TodoStore{T}"/>),
/// nimmt immer zuerst diese Sperre, sonst droht ein Deadlock.
/// </summary>
internal static class AccountLock
{
    public static Task LockAccountAsync(this HusketyDbContext db, Guid ownerId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlAsync($"SELECT 1 FROM users WHERE \"Id\" = {ownerId} FOR UPDATE", cancellationToken);
}
