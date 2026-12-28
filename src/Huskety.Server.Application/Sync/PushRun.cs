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
    private readonly Dictionary<Guid, DateTimeOffset?> _known = [];
    private readonly HashSet<(Guid Id, string Kind)> _purged = [];

    public async Task<IReadOnlyList<ChangeResult>> RunAsync(IReadOnlyList<SyncChange> changes, CancellationToken cancellationToken)
    {
        foreach (var (changeId, clampedAt) in await sync.KnownChangesAsync(ownerId, changes.Select(change => change.ChangeId).ToList(), cancellationToken))
        {
            _known[changeId] = clampedAt;
        }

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
        // Der begrenzte Zeitstempel der ersten Antwort wird mitgeliefert, falls die App sie nie erhalten hat.
        if (_known.TryGetValue(change.ChangeId, out var knownClamp))
        {
            return new(change.ChangeId, SyncKinds.Accepted, null, knownClamp);
        }

        var (at, clamped) = await EffectiveTimeAsync(change, cancellationToken);
        var reason = await ReasonAsync(change, at, cancellationToken);
        if (reason is not null)
        {
            return new(change.ChangeId, SyncKinds.Rejected, reason);
        }

        DateTimeOffset? clampedAt = clamped ? at : null;
        _known[change.ChangeId] = clampedAt;
        sync.Add(AppliedChange.Create(change.ChangeId, ownerId, now, clampedAt));
        return new(change.ChangeId, SyncKinds.Accepted, null, clampedAt);
    }

    /// <summary>
    /// Zeitstempel mehr als 5 Minuten in der Zukunft setzt der Server auf seine eigene Zeit. Jede begrenzte Aenderung eines
    /// Pushs bekommt eine Mikrosekunde mehr als die vorige: So bleibt die Reihenfolge der Aenderungen desselben Feldes
    /// erhalten und die neuere gewinnt (kein Gleichstand).
    /// </summary>
    private async Task<(DateTimeOffset At, bool Clamped)> EffectiveTimeAsync(SyncChange change, CancellationToken cancellationToken)
    {
        var at = new DateTimeOffset(change.ChangedAt.UtcDateTime).StorageTruncated();
        if (at <= now + SyncKinds.MaxClockAhead)
        {
            return (at, false);
        }

        // Ein begrenzter Zeitstempel war vor der Begrenzung neuer als jeder erlaubte. Liegt am Eintrag schon ein Zeitstempel
        // zwischen "jetzt" und der Toleranz, kommt die begrenzte Aenderung knapp darueber: Sonst verlore sie auf dem Server,
        // obwohl sie auf dem sendenden Geraet (mit dem Original) gewonnen hat, und die Staende liefen dauerhaft auseinander.
        var candidate = now.AddTicks(_clamped++ * _ticksPerMicrosecond);
        if (kinds.Find(change.Kind ?? string.Empty) is { } kind
            && await kind.LatestStampAsync(ownerId, change.Id, cancellationToken) is { } latest
            && latest >= candidate)
        {
            candidate = latest.AddTicks(_ticksPerMicrosecond);
        }

        return (candidate, true);
    }

    /// <summary>Wendet die Aenderung an. Gibt den Grund der Ablehnung zurueck, bei Erfolg <c>null</c>.</summary>
    private async Task<string?> ReasonAsync(SyncChange change, DateTimeOffset at, CancellationToken cancellationToken)
    {
        if (kinds.Find(change.Kind ?? string.Empty) is not { } kind)
        {
            return SyncReasons.UnknownKind;
        }

        // Fuer endgueltig entfernte Eintraege wird nichts angewendet; die App darf die Aenderung verwerfen.
        if (_purged.Contains((change.Id, kind.Name)))
        {
            return SyncReasons.Purged;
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
