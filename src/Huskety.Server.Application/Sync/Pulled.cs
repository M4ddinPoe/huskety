using System.Text.Json;
using Huskety.Contracts;
using Huskety.Domain.Sync;

namespace Huskety.Server.Application.Sync;

/// <summary>Erzeugt <see cref="PulledChange"/> aus gespeicherten Feldern.</summary>
internal static class Pulled
{
    public static PulledChange Of<T>(string kind, Guid id, string field, Versioned<T> versioned) =>
        Of(kind, id, field, versioned, value => value);

    public static PulledChange Of<T>(string kind, Guid id, string field, Versioned<T> versioned, Func<T, object?> toJson) =>
        new(kind, id, field, JsonSerializer.SerializeToElement(toJson(versioned.Value)), versioned.ChangedAt, versioned.Device);

    /// <summary>Ein Eintrag, dessen Felder noch nie gesetzt wurden, liefert nichts (Zeitpunkt = Beginn der Zeitrechnung, ohne Geraet).</summary>
    public static IEnumerable<PulledChange> WithoutUnset(IEnumerable<PulledChange> changes) =>
        changes.Where(change => change.Device.Length > 0);

    public static PulledChange Purged(Tombstone tombstone) => new(
        tombstone.Kind,
        tombstone.Id,
        SyncKinds.PurgedField,
        JsonSerializer.SerializeToElement(true),
        tombstone.RemovedAt,
        string.Empty);
}
