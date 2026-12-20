using Huskety.Contracts;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Statusadresse unter /api/v1/status. Braucht keine Anmeldung und liefert keine Nutzerdaten.</summary>
internal static class StatusEndpoints
{
    public static IEndpointRouteBuilder MapStatusEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(ApiRoutes.Status, () => new StatusResponse("Huskety", "ok"));
        return endpoints;
    }
}
