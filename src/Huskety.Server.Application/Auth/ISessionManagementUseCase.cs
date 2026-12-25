namespace Huskety.Server.Application.Auth;

/// <summary>Geraete (Sitzungen) des angemeldeten Kontos ansehen und abmelden.</summary>
public interface ISessionManagementUseCase
{
    /// <summary>Alle gueltigen Sitzungen des Kontos, die zuletzt genutzten zuerst.</summary>
    Task<IReadOnlyList<SessionSummary>> ListAsync(Guid userId, Guid? currentSessionId, CancellationToken cancellationToken);

    /// <summary>Beendet eine Sitzung des Kontos. <c>false</c>, wenn es sie nicht gibt oder sie einem anderen Konto gehoert.</summary>
    Task<bool> EndAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken);
}
