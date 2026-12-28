using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Sync;

/// <summary>Live-Aktualisierung (US-408): meldet, bis zu welcher Nummer es Aenderungen des eigenen Kontos gibt.</summary>
public interface IChangeEventsUseCase
{
    /// <summary>
    /// Zuerst den aktuellen Stand, danach jede hoehere Nummer. Nur Nummern des eigenen Kontos, nie Inhalte. Die Folge endet
    /// beim Abbruch oder wenn Meldungen verloren sein koennen; der Client verbindet sich dann neu und bekommt den Stand erneut.
    /// </summary>
    IAsyncEnumerable<long> WatchAsync(Actor actor, CancellationToken cancellationToken);
}
