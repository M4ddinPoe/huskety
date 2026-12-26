using Huskety.Contracts;

namespace Huskety.Server.Application.Sync;

internal interface ISyncKind
{
    string Name { get; }

    /// <summary>Wendet eine Aenderung an und legt den Eintrag bei Bedarf an. Gibt den Ablehnungsgrund oder <c>null</c> zurueck.</summary>
    Task<string?> ApplyAsync(Guid ownerId, SyncChange change, DateTimeOffset at, string device, CancellationToken cancellationToken);

    /// <summary>Entfernt den Eintrag endgueltig und merkt eine Loeschmarkierung. Gibt den Ablehnungsgrund oder <c>null</c> zurueck.</summary>
    Task<string?> PurgeAsync(Guid ownerId, Guid id, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Die Felder des Eintrags als Aenderungen. Leer, wenn <paramref name="item"/> nicht von dieser Art ist.</summary>
    IEnumerable<PulledChange> Read(object item);
}
