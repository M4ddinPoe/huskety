using Huskety.Contracts;

namespace Huskety.Server.Application.Sync;

internal interface ISyncKind
{
    string Name { get; }

    /// <summary>Laedt die Eintraege des Kontos zu den Ids in einer Abfrage, damit die Aenderungen keine einzelnen Abfragen brauchen.</summary>
    Task PreloadAsync(Guid ownerId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>Ob das Konto einen Eintrag mit der Id dieser Art hat, auch im Papierkorb.</summary>
    Task<bool> ExistsAsync(Guid ownerId, Guid id, CancellationToken cancellationToken);

    /// <summary>Wendet eine Aenderung an und legt den Eintrag bei Bedarf an. Gibt den Ablehnungsgrund oder <c>null</c> zurueck.</summary>
    Task<string?> ApplyAsync(Guid ownerId, SyncChange change, DateTimeOffset at, string device, CancellationToken cancellationToken);

    /// <summary>Entfernt den Eintrag endgueltig und merkt eine Loeschmarkierung. Gibt den Ablehnungsgrund oder <c>null</c> zurueck.</summary>
    Task<string?> PurgeAsync(Guid ownerId, Guid id, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Der juengste Zeitstempel eines Feldes des Eintrags, <c>null</c> ohne Eintrag.</summary>
    Task<DateTimeOffset?> LatestStampAsync(Guid ownerId, Guid id, CancellationToken cancellationToken);

    /// <summary>Die Felder des Eintrags als Aenderungen. Leer, wenn <paramref name="item"/> nicht von dieser Art ist.</summary>
    IEnumerable<PulledChange> Read(object item);
}
