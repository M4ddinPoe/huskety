using System.Net;

namespace Huskety.Server.Infrastructure.Outbound;

/// <summary>Loest Namen ueber das System-DNS auf.</summary>
internal sealed class DnsHostResolver : IHostResolver
{
    public Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken) =>
        Dns.GetHostAddressesAsync(host, cancellationToken);
}
