using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Sync;

/// <summary>
/// Das, was die Eintragsarten eines Pushs gemeinsam brauchen: der Speicher der Loeschspuren, die bereits vergebenen Ids
/// (Ids gelten artuebergreifend) und die Pruefung von Verweisen auf Eintraege anderer Arten. Gilt nur fuer einen Aufruf.
/// </summary>
internal sealed class SyncScope(ISyncStore sync)
{
    private Func<string, Guid, Guid, CancellationToken, Task<bool>> _exists = (_, _, _, _) => Task.FromResult(false);

    public ISyncStore Sync => sync;

    /// <summary>Ids, die bei irgendeinem Konto vergeben sind, einschliesslich der in diesem Push angelegten.</summary>
    public HashSet<Guid> TakenIds { get; } = [];

    public void UseResolver(Func<string, Guid, Guid, CancellationToken, Task<bool>> exists) => _exists = exists;

    /// <summary>Ob das Konto den Eintrag der Art kennt (auch im Papierkorb, auch wenn er in diesem Push angelegt wurde).</summary>
    public Task<bool> ExistsAsync(Guid ownerId, Reference target, CancellationToken cancellationToken) =>
        _exists(target.Kind, ownerId, target.Id, cancellationToken);
}
