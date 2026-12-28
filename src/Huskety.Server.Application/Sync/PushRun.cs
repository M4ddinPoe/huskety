using System.Text.Json;
using Huskety.Contracts;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Sync;

/// <summary>Ein Push: wendet die Aenderungen der Reihe nach an. Gilt nur fuer einen Aufruf.</summary>
internal sealed class PushRun(Guid ownerId, string device, SyncKindSet kinds, ISyncStore sync, DateTimeOffset now)
{
    private const long _ticksPerMicrosecond = 10;

    private long _clamped;
    private readonly HashSet<Guid> _known = [];
    private readonly HashSet<(Guid Id, string Kind)> _purged = [];

    public async Task<IReadOnlyList<ChangeResult>> RunAsync(IReadOnlyList<SyncChange> changes, CancellationToken cancellationToken)
    {
        _known.UnionWith(await sync.KnownChangesAsync(ownerId, changes.Select(change => change.ChangeId).ToList(), cancellationToken));
        _purged.UnionWith(await sync.PurgedAsync(ownerId, changes.Select(change => change.Id).Distinct().ToList(), cancellationToken));
        await kinds.PreloadAsync(ownerId, changes.Select(change => change.Id).Distinct().ToList(), cancellationToken);
        var results = new List<ChangeResult>(changes.Count);
        foreach (var change in changes)
        {
            results.Add(await ApplyAsync(change, cancellationToken));
        }

        return results;
    }

    private async Task<ChangeResult> ApplyAsync(SyncChange change, CancellationToken cancellationToken)
    {
        // Bekannt (etwa nach einem Abbruch vor der Bestaetigung): ignorieren und trotzdem bestaetigen.
        if (!_known.Add(change.ChangeId))
        {
            return new(change.ChangeId, SyncKinds.Accepted, null);
        }

        var (at, clamped) = EffectiveTime(change);
        var reason = await ReasonAsync(change, at, cancellationToken);
        if (reason is not null)
        {
            _known.Remove(change.ChangeId);
            return new(change.ChangeId, SyncKinds.Rejected, reason);
        }

        sync.Add(AppliedChange.Create(change.ChangeId, ownerId, now));
        return new(change.ChangeId, SyncKinds.Accepted, null, clamped ? at : null);
    }

    /// <summary>
    /// Zeitstempel mehr als 5 Minuten in der Zukunft setzt der Server auf seine eigene Zeit. Jede begrenzte Aenderung eines
    /// Pushs bekommt eine Mikrosekunde mehr als die vorige: So bleibt die Reihenfolge der Aenderungen desselben Feldes
    /// erhalten und die neuere gewinnt (kein Gleichstand).
    /// </summary>
    private (DateTimeOffset At, bool Clamped) EffectiveTime(SyncChange change)
    {
        var at = new DateTimeOffset(change.ChangedAt.UtcDateTime).StorageTruncated();
        if (at <= now + SyncKinds.MaxClockAhead)
        {
            return (at, false);
        }

        return (now.AddTicks(_clamped++ * _ticksPerMicrosecond), true);
    }

    /// <summary>Wendet die Aenderung an. Gibt den Grund der Ablehnung zurueck, bei Erfolg <c>null</c>.</summary>
    private async Task<string?> ReasonAsync(SyncChange change, DateTimeOffset at, CancellationToken cancellationToken)
    {
        if (kinds.Find(change.Kind ?? string.Empty) is not { } kind)
        {
            return SyncReasons.UnknownKind;
        }

        // Fuer endgueltig entfernte Eintraege werden spaetere Aenderungen derselben Art ignoriert.
        if (_purged.Contains((change.Id, kind.Name)))
        {
            return null;
        }

        if (change.Field == SyncKinds.PurgedField)
        {
            return await PurgeAsync(kind, change, cancellationToken);
        }

        return await kind.ApplyAsync(ownerId, change, at, device, cancellationToken);
    }

    private async Task<string?> PurgeAsync(ISyncKind kind, SyncChange change, CancellationToken cancellationToken)
    {
        if (change.Value.ValueKind != JsonValueKind.True)
        {
            return SyncReasons.InvalidValue;
        }

        var reason = await kind.PurgeAsync(ownerId, change.Id, now, cancellationToken);
        if (reason is null)
        {
            _purged.Add((change.Id, kind.Name));
        }

        return reason;
    }
}
