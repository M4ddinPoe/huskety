using System.Text.Json;
using Huskety.Contracts;

namespace Huskety.Server.Application.Todos;

/// <summary>Einstellungen des eigenen Kontos ueber die API, vorerst nur die Zeitzone.</summary>
public interface IAccountUseCase
{
    Task<TodoResult<AccountResponse>> GetAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>JSON Merge Patch mit dem Feld <c>timeZone</c> (IANA-Name, <c>null</c> setzt auf die Zeitzone des Servers zurueck).</summary>
    Task<TodoResult<AccountResponse>> PatchAsync(Guid userId, JsonElement patch, CancellationToken cancellationToken);
}
