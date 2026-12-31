using Huskety.Server.Application.Status;

namespace Huskety.Server.Api.Endpoints;

/// <summary>
/// Gesundheitsadresse fuer Docker und Ueberwachung. Ohne Anmeldung, liefert nur <c>ok</c> oder <c>unavailable</c>,
/// keine Version. Nicht Teil der API und daher nicht in der OpenAPI-Beschreibung.
/// </summary>
internal static class HealthEndpoints
{
    public const string Route = "/health";
    public const string Healthy = "ok";
    public const string Unhealthy = "unavailable";

    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(Route, CheckAsync).ExcludeFromDescription();
        return endpoints;
    }

    private static async Task<IResult> CheckAsync(IServerStatusUseCase status, HttpContext context, CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";
        return await status.IsHealthyAsync(cancellationToken)
            ? Results.Text(Healthy, "text/plain")
            : Results.Text(Unhealthy, "text/plain", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}
