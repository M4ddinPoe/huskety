using Huskety.Contracts;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Ai;

/// <summary>Eigener KI-Zugang des angemeldeten Kontos unter /api/v1/account/ai (US-602a).</summary>
public interface IAccountAiUseCase
{
    /// <summary>Der eigene Zugang (leer ohne einen) und welcher Zugang gerade gilt.</summary>
    Task<AccountAiResponse> GetAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Speichert den eigenen Zugang, sofern der Admin eigene Zugaenge erlaubt.</summary>
    Task<AccountAiPutResult> PutAsync(Guid userId, AccountAiRequest request, CancellationToken cancellationToken);

    /// <summary>Entfernt den eigenen Zugang. Geht auch, wenn der Admin eigene Zugaenge abgeschaltet hat.</summary>
    Task<TodoOutcome> DeleteAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Prueft den gerade geltenden Zugang mit <c>GET {Basis-URL}/models</c>; <c>null</c>, wenn keiner gilt.</summary>
    Task<AiCheckResult?> TestAsync(Guid userId, CancellationToken cancellationToken);
}
