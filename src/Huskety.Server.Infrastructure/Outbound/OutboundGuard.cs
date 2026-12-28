using System.Net;
using Huskety.Server.Application.Configuration;
using Huskety.Server.Application.Outbound;

namespace Huskety.Server.Infrastructure.Outbound;

/// <summary>
/// Loest das Ziel eines ausgehenden Aufrufs auf und prueft jede Adresse. Zeigt der Name auch nur auf eine
/// gesperrte Adresse, wird der ganze Aufruf abgelehnt. Verbunden wird nur mit den hier geprueften Adressen,
/// eine zweite Namensaufloesung (DNS-Rebinding) gibt es nicht.
/// </summary>
internal sealed class OutboundGuard(HusketySettings settings, IHostResolver resolver)
{
    public async Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken)
    {
        var addresses = IPAddress.TryParse(host.Trim('[', ']'), out var literal)
            ? [literal]
            : await resolver.ResolveAsync(host, cancellationToken).ConfigureAwait(false);
        if (addresses.Length == 0)
        {
            throw new OutboundBlockedException("Das Ziel des ausgehenden Aufrufs hat keine Adresse.");
        }

        var unwrapped = addresses.Select(BlockedNetworks.Unwrap).ToArray();
        if (unwrapped.Any(IsBlocked))
        {
            throw new OutboundBlockedException();
        }

        return unwrapped;
    }

    public bool IsBlocked(IPAddress address) =>
        BlockedNetworks.Contains(address) && !IsAllowed(BlockedNetworks.Unwrap(address));

    private bool IsAllowed(IPAddress address) =>
        settings.OutboundAllow.Any(network => network.Contains(address) || network.Contains(address.MapToIPv6()));
}
