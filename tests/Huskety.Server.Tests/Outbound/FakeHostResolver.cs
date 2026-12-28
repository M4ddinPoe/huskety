using System.Net;
using Huskety.Server.Infrastructure.Outbound;

namespace Huskety.Server.Tests.Outbound;

/// <summary>Namensaufloesung ohne echtes DNS: kennt nur die eingetragenen Namen.</summary>
internal sealed class FakeHostResolver(params (string Host, string[] Addresses)[] entries) : IHostResolver
{
    public int Calls { get; private set; }

    public Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken)
    {
        Calls++;
        var addresses = entries.Where(entry => entry.Host == host).SelectMany(entry => entry.Addresses);
        return Task.FromResult(addresses.Select(IPAddress.Parse).ToArray());
    }
}
