using System.Text.Json;
using Huskety.App.Infrastructure.Persistence;
using Huskety.Contracts;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>Gemeinsamer Ablauf einer Eintragsart. Die Unterklassen legen nur fest, wie Felder gelesen und zusammengefuehrt werden.</summary>
internal abstract class SyncKind<TEntity>(SqliteRepository<TEntity> repository) : ISyncKind
    where TEntity : class
{
    protected static readonly DateTimeOffset Never = DateTimeOffset.MinValue;

    public abstract string Kind { get; }

    protected abstract bool IsInbox(TEntity entity);

    protected abstract bool IsPurged(TEntity entity);

    /// <summary>Ein leerer Eintrag mit der Kennung; jedes abgeholte Feld ist neuer als seine Platzhalterwerte.</summary>
    protected abstract TEntity Create(Guid id, DateTimeOffset at);

    protected abstract TEntity Apply(TEntity entity, string field, JsonElement value, Stamp stamp);

    protected abstract TEntity Purge(TEntity entity, Stamp stamp);

    protected abstract IEnumerable<(string Field, JsonElement Value, DateTimeOffset At)> Read(TEntity entity);

    public async Task<EntitySnapshot?> SnapshotAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await repository.FindAsync(id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        var fields = Read(entity).ToDictionary(item => item.Field, item => new FieldValue(item.Value, item.At));
        return new EntitySnapshot(IsPurged(entity), IsInbox(entity), fields);
    }

    public async Task<bool> ApplyAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid id,
        IReadOnlyList<PulledChange> changes,
        SyncContext context,
        CancellationToken cancellationToken)
    {
        var original = await repository.FindInAsync(connection, transaction, id, cancellationToken);
        if (original is not null && IsPurged(original))
        {
            // Endgueltig entfernt: weitere Aenderungen fuer diese Kennung gelten nicht mehr.
            return false;
        }

        var entity = original;
        foreach (var change in changes)
        {
            entity = Merge(entity, id, change, context);
        }

        if (entity is null || entity.Equals(original))
        {
            return false;
        }

        await repository.SaveInAsync(connection, transaction, entity, cancellationToken);
        return true;
    }

    private TEntity? Merge(TEntity? entity, Guid id, PulledChange change, SyncContext context)
    {
        var stamp = context.StampOf(Kind, id, change);
        if (change.Field == SyncKinds.PurgedField)
        {
            // Ein endgueltig entfernter Eintrag, den es hier nie gab, braucht keine Markierung.
            return entity is not null && change.Value.ValueKind == JsonValueKind.True ? Purge(entity, stamp) : entity;
        }

        return Apply(entity ?? Create(id, change.ChangedAt), change.Field, change.Value, stamp);
    }
}
