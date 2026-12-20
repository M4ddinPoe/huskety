namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Lokaler Speicher fuer eine syncfaehige Entitaet. Geloeschte Eintraege bleiben als Markierung
/// erhalten und werden mitgeliefert; wer nur sichtbare Eintraege braucht, filtert selbst.
/// </summary>
public interface ISyncRepository<TEntity>
    where TEntity : class
{
    /// <summary>Legt die Entitaet an oder ueberschreibt den vorhandenen Eintrag mit gleicher Kennung.</summary>
    Task SaveAsync(TEntity entity, CancellationToken cancellationToken);

    /// <summary>Speichert alle Entitaeten in einer Transaktion: entweder ganz oder gar nicht.</summary>
    Task SaveAllAsync(IReadOnlyList<TEntity> entities, CancellationToken cancellationToken);

    Task<TEntity?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<TEntity>> ListAsync(CancellationToken cancellationToken);
}
