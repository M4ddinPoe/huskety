using Huskety.Contracts;
using Huskety.Server.Application.Setup;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Ersteinrichtung unter /api/v1/setup. Braucht keine Anmeldung, der Einrichtungscode schuetzt sie.</summary>
internal static class SetupEndpoints
{
    public static IEndpointRouteBuilder MapSetupEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(ApiRoutes.SetupStatus, GetStatusAsync);
        endpoints.MapPost(ApiRoutes.Setup, CompleteAsync);
        return endpoints;
    }

    private static async Task<IResult> GetStatusAsync(IAccountSetupUseCase useCase, CancellationToken cancellationToken) =>
        Results.Ok(new SetupStatusResponse(await useCase.IsAdminRequiredAsync(cancellationToken)));

    private static async Task<IResult> CompleteAsync(
        SetupRequest request,
        IAccountSetupUseCase useCase,
        CancellationToken cancellationToken)
    {
        var outcome = await useCase.CompleteAsync(
            request.Code ?? string.Empty,
            request.UserName ?? string.Empty,
            request.Password ?? string.Empty,
            cancellationToken);
        return outcome switch
        {
            SetupOutcome.Created => Results.NoContent(),
            SetupOutcome.AlreadyCompleted => ProblemResults.Create(
                StatusCodes.Status409Conflict, ProblemTypes.SetupCompleted, "Setup is already completed."),
            SetupOutcome.InputInvalid => ProblemResults.Create(
                StatusCodes.Status400BadRequest, ProblemTypes.Validation, "User name or password is not valid."),
            SetupOutcome.CodeLocked => ProblemResults.Create(
                StatusCodes.Status429TooManyRequests, ProblemTypes.SetupCodeLocked, "Setup code is locked until restart."),
            _ => ProblemResults.Create(
                StatusCodes.Status403Forbidden, ProblemTypes.SetupCodeInvalid, "Setup code is not valid."),
        };
    }
}
