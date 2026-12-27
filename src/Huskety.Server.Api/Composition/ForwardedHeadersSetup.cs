using Huskety.Server.Application.Configuration;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace Huskety.Server.Api.Composition;

/// <summary>
/// Akzeptiert Forwarded Headers nur von den Proxys aus HUSKETY_TRUSTED_PROXIES. Ist die Liste leer,
/// bleiben die Header unbeachtet (auch die Standardvorgabe fuer Loopback gilt nicht).
/// </summary>
internal sealed class ForwardedHeadersSetup(HusketySettings settings) : IConfigureOptions<ForwardedHeadersOptions>
{
    public void Configure(ForwardedHeadersOptions options)
    {
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        if (settings.TrustedProxies.Count == 0)
        {
            options.ForwardedHeaders = ForwardedHeaders.None;
            return;
        }

        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        foreach (var network in settings.TrustedProxies)
        {
            options.KnownIPNetworks.Add(network);
        }
    }
}
