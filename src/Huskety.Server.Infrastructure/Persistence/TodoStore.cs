using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Huskety.Server.Infrastructure.Persistence;

/// <summary>Gemeinsame Grundlage der Speicher: Suche, Seiten und Anlegen, immer begrenzt auf das Konto.</summary>
internal abstract class TodoStore<T>(HusketyDbContext db) : ITodoStore<T>
    where T : class, IOwnedRecord
{
    private const long _idLockKey = 4837201;

    private IDbContextTransaction? _own;

    protected HusketyDbContext Db => db;

    public Task<T?> FindAsync(Guid ownerId, Guid id, CancellationToken cancellationToken) =>
        Db.Set<T>().FirstOrDefaultAsync(
            item => EF.Property<Guid>(item, "OwnerId") == ownerId && EF.Property<Guid>(item, "Id") == id, cancellationToken);

    public async Task<T?> FindForUpdateAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        if (Db.Database.CurrentTransaction is null)
        {
            // Wird mit SaveAsync abgeschlossen; ohne Speichern verwirft sie der Kontext am Ende des Aufrufs.
            _own = await Db.Database.BeginTransactionAsync(cancellationToken);
        }

        await Db.LockAccountAsync(ownerId, cancellationToken);
        return await FindAsync(ownerId, id, cancellationToken);
    }

    public async Task<IReadOnlyList<T>> FindManyAsync(Guid ownerId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        await Db.Set<T>()
            .Where(item => EF.Property<Guid>(item, "OwnerId") == ownerId && ids.Contains(EF.Property<Guid>(item, "Id")))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<T>> PageAsync(Guid ownerId, Guid? after, int take, CancellationToken cancellationToken) =>
        await Paged(Alive(ownerId), after, take).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<T>> AllAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await Alive(ownerId).AsNoTracking().OrderBy(item => EF.Property<Guid>(item, "Id")).ToListAsync(cancellationToken);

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
        // Ohne umgebende Arbeitseinheit eine eigene: die Sperre der Id-Vergabe gilt bis zum Speichern.
        await using var own = Db.Database.CurrentTransaction is null
            ? await Db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        // Wie im Push zuerst das Konto, dann die Id-Vergabe sperren: in umgekehrter Reihenfolge blockieren sich beide gegenseitig.
        await Db.LockAccountAsync(item.OwnerId, cancellationToken);
        if (!await TryStageAsync(item, cancellationToken))
        {
            return false;
        }

        await Db.SaveChangesAsync(cancellationToken);
        if (own is not null)
        {
            await own.CommitAsync(cancellationToken);
        }

        return true;
    }

    public void Stage(T item) => Db.Set<T>().Add(item);

    public void Remove(T item) => Db.Set<T>().Remove(item);

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        await Db.SaveChangesAsync(cancellationToken);
        if (_own is not null)
        {
            await _own.CommitAsync(cancellationToken);
            await _own.DisposeAsync();
            _own = null;
        }
    }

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
    public async Task<bool> IsIdTakenAsync(Guid id, CancellationToken cancellationToken)
    {
        await LockIdsAsync(cancellationToken);
        return Db.ChangeTracker.Entries<IOwnedRecord>().Any(entry => entry.State == EntityState.Added && entry.Entity.Id == id)
            || Db.ChangeTracker.Entries<Tombstone>().Any(entry => entry.State == EntityState.Added && entry.Entity.Id == id)
            || await Db.Folders.AnyAsync(item => item.Id == id, cancellationToken)
            || await Db.Lists.AnyAsync(item => item.Id == id, cancellationToken)
            || await Db.Tasks.AnyAsync(item => item.Id == id, cancellationToken)
            || await Db.Tombstones.AnyAsync(item => item.Id == id, cancellationToken);
    }

    public async Task<IReadOnlySet<Guid>> TakenIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        await LockIdsAsync(cancellationToken);
        var taken = Db.ChangeTracker.Entries<IOwnedRecord>().Where(entry => entry.State == EntityState.Added).Select(entry => entry.Entity.Id)
            .Concat(Db.ChangeTracker.Entries<Tombstone>().Where(entry => entry.State == EntityState.Added).Select(entry => entry.Entity.Id))
            .Where(ids.Contains)
            .ToHashSet();
        taken.UnionWith(await Db.Folders.Where(item => ids.Contains(item.Id)).Select(item => item.Id).ToListAsync(cancellationToken));
        taken.UnionWith(await Db.Lists.Where(item => ids.Contains(item.Id)).Select(item => item.Id).ToListAsync(cancellationToken));
        taken.UnionWith(await Db.Tasks.Where(item => ids.Contains(item.Id)).Select(item => item.Id).ToListAsync(cancellationToken));
        taken.UnionWith(await Db.Tombstones.Where(item => ids.Contains(item.Id)).Select(item => item.Id).ToListAsync(cancellationToken));
        return taken;
    }

    /// <summary>
    /// Es gibt keine Datenbankregel fuer artuebergreifend eindeutige Ids: Wer Ids prueft und vergibt, haelt bis zum Ende
    /// seiner Arbeitseinheit eine gemeinsame Sperre. So ueberholt kein anderer Aufruf (auch kein anderes Konto) die Pruefung.
    /// Die Zeile des Kontos muss vorher gesperrt sein (<see cref="AccountLock"/>).
    /// </summary>
    private async Task LockIdsAsync(CancellationToken cancellationToken)
    {
        if (Db.Database.CurrentTransaction is not null)
        {
            await Db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({_idLockKey})", cancellationToken);
        }
    }
}
