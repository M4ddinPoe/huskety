using System.Net;

namespace Huskety.Server.Infrastructure.Outbound;

/// <summary>Namensaufloesung fuer ausgehende Aufrufe. Eigener Port, damit Tests ohne echtes DNS auskommen.</summary>
internal interface IHostResolver
{
    Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken);
}
