using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

/// <summary>Gemeinsame Grundlage der Speicher: Suche, Seiten und Anlegen, immer begrenzt auf das Konto.</summary>
internal abstract class TodoStore<T>(HusketyDbContext db) : ITodoStore<T>
    where T : class, IOwnedRecord
{
    protected HusketyDbContext Db => db;

    public Task<T?> FindAsync(Guid ownerId, Guid id, CancellationToken cancellationToken) =>
        Db.Set<T>().FirstOrDefaultAsync(
            item => EF.Property<Guid>(item, "OwnerId") == ownerId && EF.Property<Guid>(item, "Id") == id, cancellationToken);

    public async Task<IReadOnlyList<T>> PageAsync(Guid ownerId, Guid? after, int take, CancellationToken cancellationToken) =>
        await Paged(Alive(ownerId), after, take).ToListAsync(cancellationToken);

    public async Task<bool> TryStageAsync(T item, CancellationToken cancellationToken)
    {
        if (await IsIdTakenAsync(item.Id, cancellationToken))
        {
            return false;
        }

        Db.Set<T>().Add(item);
        return true;
    }

    public async Task<bool> TryAddAsync(T item, CancellationToken cancellationToken)
    {
        if (!await TryStageAsync(item, cancellationToken))
        {
            return false;
        }

        try
        {
            await Db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            // Zwei Aufrufe legen gleichzeitig dieselbe Id an: der Primaerschluessel meldet es, der Eintrag wird verworfen.
            Db.Entry(item).State = EntityState.Detached;
            if (await IsIdTakenAsync(item.Id, cancellationToken))
            {
                return false;
            }

            throw;
        }
    }

    public void Remove(T item) => Db.Set<T>().Remove(item);

    public Task SaveAsync(CancellationToken cancellationToken) => Db.SaveChangesAsync(cancellationToken);

    /// <summary>Alle Eintraege des Kontos ausserhalb des Papierkorbs.</summary>
    protected abstract IQueryable<T> Alive(Guid ownerId);

    /// <summary>Nach Id aufsteigend, beginnend nach <paramref name="after"/>.</summary>
    protected static IQueryable<T> Paged(IQueryable<T> query, Guid? after, int take)
    {
        if (after is { } last)
        {
            query = query.Where(item => EF.Property<Guid>(item, "Id").CompareTo(last) > 0);
        }

        return query.OrderBy(item => EF.Property<Guid>(item, "Id")).Take(take);
    }

    /// <summary>
    /// Die Id ist artuebergreifend eindeutig: Ordner, Listen, Aufgaben und Loeschspuren teilen sich einen Raum.
    /// Noch nicht gespeicherte, im selben Aufruf angelegte Eintraege zaehlen mit.
    /// </summary>
    public async Task<bool> IsIdTakenAsync(Guid id, CancellationToken cancellationToken) =>
        Db.ChangeTracker.Entries<IOwnedRecord>().Any(entry => entry.State == EntityState.Added && entry.Entity.Id == id)
        || await Db.Folders.AnyAsync(item => item.Id == id, cancellationToken)
        || await Db.Lists.AnyAsync(item => item.Id == id, cancellationToken)
        || await Db.Tasks.AnyAsync(item => item.Id == id, cancellationToken)
        || await Db.Tombstones.AnyAsync(item => item.Id == id, cancellationToken);
}
