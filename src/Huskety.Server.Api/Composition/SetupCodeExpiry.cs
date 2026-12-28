using Huskety.Server.Application.Setup;

namespace Huskety.Server.Api.Composition;

/// <summary>
/// Schreibt nach Ablauf des Einrichtungscodes einen Hinweis ohne Code auf die Konsole: Erst ein Neustart erzeugt
/// einen neuen. Ist der Code bis dahin verwendet worden, bleibt der Hinweis aus.
/// </summary>
internal static partial class SetupCodeExpiry
{
    public static void Schedule(WebApplication app, DateTimeOffset expiresAt)
    {
        var time = app.Services.GetRequiredService<TimeProvider>();
        var gate = app.Services.GetRequiredService<ISetupCodeGate>();
        var logger = app.Logger;
        var delay = expiresAt - time.GetUtcNow();
        var timer = time.CreateTimer(
            _ => NotifyIfOpen(gate, logger),
            null,
            delay > TimeSpan.Zero ? delay : TimeSpan.Zero,
            Timeout.InfiniteTimeSpan);
        app.Lifetime.ApplicationStopping.Register(timer.Dispose);
    }

    private static void NotifyIfOpen(ISetupCodeGate gate, ILogger logger)
    {
        if (gate.IsOpen)
        {
            LogSetupCodeExpired(logger);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Der Einrichtungscode ist abgelaufen. Ein Neustart des Servers erzeugt einen neuen")]
    private static partial void LogSetupCodeExpired(ILogger logger);
}
