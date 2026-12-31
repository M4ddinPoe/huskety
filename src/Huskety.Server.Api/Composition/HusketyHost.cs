using System.Globalization;
using Huskety.Contracts;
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
            app.UseHusketySecurity();
            app.MapOpenApi(ApiRoutes.OpenApi);
            app.MapHealthEndpoints();
            app.MapInfoEndpoints();
            app.MapSetupEndpoints();
            app.MapAuthEndpoints();
            app.MapAccessTokenEndpoints();
            app.MapAccountEndpoints();
            app.MapNtfyEndpoints();
            app.MapAccountAiEndpoints();
            app.MapScanEndpoints();
            app.MapFolderEndpoints();
            app.MapListEndpoints();
            app.MapTaskEndpoints();
            app.MapNoteVersionEndpoints();
            app.MapSyncEndpoints();
            app.MapEventEndpoints();
            app.MapExportEndpoints();
            app.MapImportEndpoints();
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
        var path = SetupCodeFile.PathFor(app.Configuration);
        if (setupCode is null)
        {
            SetupCodeFile.Delete(path);
            return;
        }

        SetupCodeFile.Write(path, setupCode.Code);
        var validUntil = setupCode.ExpiresAt.ToUniversalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
        LogSetupCodeIssued(app.Logger, path, validUntil);
        SetupCodeExpiry.Schedule(app, setupCode.ExpiresAt);
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Es gibt noch keinen Admin. Der Einrichtungscode steht in der Datei {Path} (gilt einmal, bis {ValidUntil} UTC)")]
    private static partial void LogSetupCodeIssued(ILogger logger, string path, string validUntil);

    [LoggerMessage(Level = LogLevel.Critical, Message = "Huskety kann nicht starten: {Reason}")]
    private static partial void LogStartupFailed(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Critical, Message = "Huskety wurde durch einen unerwarteten Fehler beendet")]
    private static partial void LogUnexpectedFailure(ILogger logger, Exception exception);
}
