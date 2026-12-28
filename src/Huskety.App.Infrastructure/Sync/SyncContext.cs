using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>Eigene Geraete-ID und die Felder, die den Serverstand ohne Zeitvergleich uebernehmen.</summary>
internal sealed record SyncContext(Guid Own, IReadOnlySet<FieldRef> Forced)
{
    public Stamp StampOf(string kind, Guid id, PulledChange change) =>
        new(change.ChangedAt, SyncDevice.Parse(change.Device), Own, IsForced(kind, id, change.Field));

    private bool IsForced(string kind, Guid id, string field) =>
        Forced.Contains(new FieldRef(kind, id, field)) || Forced.Contains(new FieldRef(kind, id, FieldRef.AllFields));
}
