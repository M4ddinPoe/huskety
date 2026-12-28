using Huskety.Server.Application.Outbound;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Infrastructure.Outbound;

internal static class OutboundHttpExtensions
{
    /// <summary>
    /// Registriert den HttpClient <see cref="OutboundHttp.ClientName"/>: gesperrte Ziele nach der Namensaufloesung,
    /// keine Weiterleitungen, Zeitlimit 60 Sekunden. Ohne Logging der Fabrik, weil Adressen Tokens enthalten koennen.
    /// </summary>
    public static IServiceCollection AddOutboundHttp(this IServiceCollection services)
    {
        services.AddSingleton<IHostResolver, DnsHostResolver>();
        services.AddSingleton<OutboundGuard>();
        services.AddSingleton<OutboundConnector>();
        services.AddHttpClient(OutboundHttp.ClientName, client => client.Timeout = OutboundHttp.Timeout)
            .ConfigurePrimaryHttpMessageHandler(provider => provider.GetRequiredService<OutboundConnector>().CreateHandler())
            .AddHttpMessageHandler(() => new OutboundBlockedHandler())
            .RemoveAllLoggers();
        return services;
    }
}
