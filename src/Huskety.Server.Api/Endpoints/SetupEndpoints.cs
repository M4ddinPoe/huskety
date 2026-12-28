using System.Globalization;
using Huskety.Contracts;
using Huskety.Server.Application.Setup;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Ersteinrichtung unter /api/v1/setup. Braucht keine Anmeldung, der Einrichtungscode schuetzt sie.</summary>
internal static partial class SetupEndpoints
{
    private const string _logCategory = "Huskety.Server.Api.Endpoints.SetupEndpoints";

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
        HttpContext context,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        var result = await useCase.CompleteAsync(
            new SetupInput(
                request.Code ?? string.Empty,
                request.UserName ?? string.Empty,
                request.Password ?? string.Empty,
                context.Connection.RemoteIpAddress),
            cancellationToken);
        if (result.NewLock is { } lockDuration)
        {
            LogSourceLocked(loggers.CreateLogger(_logCategory), lockDuration.TotalMinutes);
        }

        if (result.RetryAfter is { } retryAfter)
        {
            context.Response.Headers.RetryAfter =
                Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        return ToResponse(result.Outcome);
    }

    private static IResult ToResponse(SetupOutcome outcome) => outcome switch
    {
        SetupOutcome.Created => Results.NoContent(),
        SetupOutcome.AlreadyCompleted => ProblemResults.Create(
            StatusCodes.Status409Conflict, ProblemTypes.SetupCompleted, "Setup is already completed."),
        SetupOutcome.InputInvalid => ProblemResults.Create(
            StatusCodes.Status400BadRequest, ProblemTypes.Validation, "User name or password is not valid."),
        SetupOutcome.CodeLocked => ProblemResults.Create(
            StatusCodes.Status429TooManyRequests, ProblemTypes.SetupCodeLocked, "Too many wrong setup codes, try again later."),
        _ => ProblemResults.Create(
            StatusCodes.Status403Forbidden, ProblemTypes.SetupCodeInvalid, "Setup code is not valid."),
    };

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Sperre (Einrichtung): zu viele falsche Einrichtungscodes, Quelladresse fuer {Minutes} Minuten gesperrt")]
    private static partial void LogSourceLocked(ILogger logger, double minutes);
}
