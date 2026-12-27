using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class UserRepository(HusketyDbContext db) : IUserRepository
{
    private const long _firstAdminLockKey = 0x4855534B45545932; // "HUSKETY2"

    public Task<bool> AnyAdminAsync(CancellationToken cancellationToken) =>
        db.Users.AnyAsync(user => user.Role == UserRole.Admin, cancellationToken);

    public Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken) =>
        db.Users.CountAsync(user => user.Role == UserRole.Admin && user.LockedAt == null, cancellationToken);

    public Task<User?> FindByNormalizedUserNameAsync(string normalizedUserName, CancellationToken cancellationToken) =>
        db.Users.FirstOrDefaultAsync(user => user.NormalizedUserName == normalizedUserName, cancellationToken);

    public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Users.FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

    public async Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking().OrderBy(user => user.NormalizedUserName).ToListAsync(cancellationToken);

    public async Task<bool> TryAddAsync(User user, CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(existing => existing.NormalizedUserName == user.NormalizedUserName, cancellationToken))
        {
            return false;
        }

        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            if (await NameExistsAfterFailureAsync(user, cancellationToken))
            {
                return false;
            }

            throw;
        }
    }

    public Task SaveAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    /// <summary>
    /// Pruefen und Anlegen laufen unter einer Advisory Lock der Datenbank. So entsteht auch dann nur ein
    /// Admin, wenn mehrere Server-Instanzen (mit je eigenem Einrichtungscode) gleichzeitig einrichten.
    /// </summary>
    public async Task<bool> TryAddFirstAdminAsync(User admin, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({_firstAdminLockKey})", cancellationToken);
        if (await AnyAdminAsync(cancellationToken))
        {
            return false;
        }

        db.Users.Add(admin);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    // Zwei Admins legen gleichzeitig denselben Namen an: der Unique-Index meldet es, der Eintrag wird verworfen.
    private async Task<bool> NameExistsAfterFailureAsync(User user, CancellationToken cancellationToken)
    {
        db.Entry(user).State = EntityState.Detached;
        return await db.Users.AnyAsync(existing => existing.NormalizedUserName == user.NormalizedUserName, cancellationToken);
    }
}
