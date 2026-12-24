using Huskety.Server.Api.Endpoints;
using Huskety.Server.Application.Configuration;
using Huskety.Server.Application.Startup;

namespace Huskety.Server.Api.Composition;

/// <summary>Startet den Server: Einstellungen pruefen, Datenbank migrieren, Einrichtungscode ausgeben, laufen.</summary>
internal static partial class HusketyHost
{
    /// <returns>0 nach regulaerem Ende, 1 wenn der Server nicht starten konnte oder unerwartet endet.</returns>
    public static async Task<int> RunHusketyAsync(this WebApplication app)
    {
        try
        {
            _ = app.Services.GetRequiredService<HusketySettings>();
            app.UseForwardedHeaders();
            app.MapStatusEndpoints();
            app.MapSetupEndpoints();
            app.MapAuthEndpoints();
            await BootstrapAsync(app);
            await app.RunAsync();
            return 0;
        }
        catch (StartupException exception)
        {
            LogStartupFailed(app.Logger, exception.Message);
            return 1;
        }
        catch (Exception exception)
        {
            LogUnexpectedFailure(app.Logger, exception);
            return 1;
        }
    }

    private static async Task BootstrapAsync(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var bootstrap = scope.ServiceProvider.GetRequiredService<IServerBootstrap>();
        var setupCode = await bootstrap.RunAsync(app.Lifetime.ApplicationStopping);
        if (setupCode is not null)
        {
            LogSetupCode(app.Logger, setupCode);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Es gibt noch keinen Admin. Einrichtungscode: {SetupCode} (gilt einmal und nur bis zum Neustart)")]
    private static partial void LogSetupCode(ILogger logger, string setupCode);

    [LoggerMessage(Level = LogLevel.Critical, Message = "Huskety kann nicht starten: {Reason}")]
    private static partial void LogStartupFailed(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Critical, Message = "Huskety wurde durch einen unerwarteten Fehler beendet")]
    private static partial void LogUnexpectedFailure(ILogger logger, Exception exception);
}
