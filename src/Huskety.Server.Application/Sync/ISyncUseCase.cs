using Huskety.Contracts;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Sync;

/// <summary>Abgleich zwischen Geraeten: erst senden (<c>push</c>), dann abholen (<c>pull</c>).</summary>
public interface ISyncUseCase
{
    /// <summary>Wendet bis zu 500 Aenderungen an. Jede wird einzeln angenommen oder abgelehnt, wiederholte Sendungen werden ignoriert.</summary>
    Task<TodoResult<PushResponse>> PushAsync(Actor actor, PushRequest request, CancellationToken cancellationToken);

    /// <summary>Liefert die Aenderungen nach <paramref name="cursor"/> (Standard 0), hoechstens <paramref name="limit"/> Eintraege.</summary>
    Task<TodoResult<PullResponse>> PullAsync(Actor actor, long? cursor, int? limit, CancellationToken cancellationToken);
}
