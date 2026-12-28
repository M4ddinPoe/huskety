using Huskety.Contracts;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>Abbildung einer Eintragsart zwischen dem App-Modell und den Feldern der API.</summary>
internal interface ISyncKind
{
    string Kind { get; }

    /// <summary>Liest den Eintrag fuer den Versand; <c>null</c>, wenn es ihn nicht (mehr) gibt.</summary>
    Task<EntitySnapshot?> SnapshotAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Fuehrt abgeholte Aenderungen eines Eintrags mit dem lokalen Stand zusammen und speichert ihn, wenn sich etwas aendert.
    /// Meldet, ob sich der lokale Stand geaendert hat.
    /// </summary>
    Task<bool> ApplyAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid id,
        IReadOnlyList<PulledChange> changes,
        SyncContext context,
        CancellationToken cancellationToken);
}
