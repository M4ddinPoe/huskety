using System.Net;

namespace Huskety.App.Application.Abstractions;

/// <summary>Loest einen Servernamen zu IP-Adressen auf. Entscheidend fuer HTTP ist die Adresse, nicht der Name.</summary>
public interface IHostResolver
{
    /// <summary>Leere Liste, wenn der Name nicht aufgeloest werden kann.</summary>
    Task<IReadOnlyList<IPAddress>> ResolveAsync(string host, CancellationToken cancellationToken);
}
