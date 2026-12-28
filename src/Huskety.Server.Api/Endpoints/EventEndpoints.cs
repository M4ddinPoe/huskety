using System.Security.Claims;
using Huskety.Contracts;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Sync;

namespace Huskety.Server.Api.Endpoints;

/// <summary>
/// Live-Aktualisierung unter /api/v1/events (US-408): Server-Sent Events mit "neue Aenderungen bis Nummer X", nie mit Inhalten.
/// Die App holt die Aenderungen dann ueber den Pull ab.
/// </summary>
internal static class EventEndpoints
{
    private const string _contentType = "text/event-stream";
    private static readonly TimeSpan _heartbeat = TimeSpan.FromSeconds(25);

    /// <summary>Danach endet der Strom und der Client verbindet sich neu; so wird die Anmeldung regelmaessig erneut geprueft.</summary>
    private static readonly TimeSpan _maxDuration = TimeSpan.FromMinutes(30);

    public static IEndpointRouteBuilder MapEventEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(ApiRoutes.Events, StreamAsync)
            .WithTags("Sync")
            .RequireAuthorization(ApiPolicies.User)
            .Produces<ChangesEvent>(StatusCodes.Status200OK, _contentType);
        return endpoints;
    }

    private static async Task StreamAsync(
        HttpContext context, ClaimsPrincipal user, IChangeEventsUseCase useCase, IHostApplicationLifetime lifetime, TimeProvider time)
    {
        using var expiry = new CancellationTokenSource(_maxDuration, time);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, lifetime.ApplicationStopping, expiry.Token);
        var response = context.Response;
        response.ContentType = _contentType;
        response.Headers.CacheControl = "no-cache";
        // nginx puffert sonst die Antwort und die Ereignisse kaemen erst verspaetet an.
        response.Headers["X-Accel-Buffering"] = "no";
        try
        {
            await new EventStreamWriter(response, time, _heartbeat).WriteAsync(useCase.WatchAsync(user.ActorOf(), stop.Token), stop.Token);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            // Client getrennt, Server faehrt herunter oder Hoechstdauer erreicht: Der Strom endet regulaer.
        }
    }
}
