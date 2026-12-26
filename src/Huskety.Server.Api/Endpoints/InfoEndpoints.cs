using Huskety.Contracts;
using Huskety.Server.Application;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Infoadresse unter /api/v1/info. Braucht keine Anmeldung und liefert keine Nutzerdaten.</summary>
internal static class InfoEndpoints
{
    public static IEndpointRouteBuilder MapInfoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            ApiRoutes.Info,
            () => new InfoResponse(ServerInfo.ServerVersion, ServerInfo.MinAppVersion, ServerInfo.ApiVersion));
        return endpoints;
    }
}
