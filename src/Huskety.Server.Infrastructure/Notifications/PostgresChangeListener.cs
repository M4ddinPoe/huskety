using System.Globalization;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Huskety.Server.Infrastructure.Notifications;

/// <summary>
/// Hoert per <c>LISTEN</c> auf den Kanal, den ein Trigger beim Erhoehen des Aenderungszaehlers eines Kontos benachrichtigt
/// (Migration <c>ChangeNotifications</c>). PostgreSQL stellt die Meldung erst nach dem Abschluss der Transaktion zu, also erst,
/// wenn die Aenderung im Pull sichtbar ist. Das gilt fuer Abgleich, REST-API und Pflege gleichermassen.
/// </summary>
internal sealed partial class PostgresChangeListener(
    HusketySettings settings, ChangeFeed feed, TimeProvider time, ILogger<PostgresChangeListener> logger) : IChangeListener
{
    /// <summary>Name des Kanals; steht ebenso in der Migration <c>ChangeNotifications</c>.</summary>
    public const string Channel = "huskety_changes";

    private static readonly TimeSpan _firstRetry = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan _maxRetry = TimeSpan.FromSeconds(60);

    private TimeSpan _retry = _firstRetry;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await ListenAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Ohne Meldungstext: Er kann Teile der Verbindungsdaten enthalten.
                LogListenFailed(exception.GetType().Name);
            }

            // Was waehrend der Unterbrechung geschah, kam bei niemandem an: alle Abonnenten beginnen neu.
            feed.Interrupted();
            if (!await WaitAsync(cancellationToken))
            {
                break;
            }
        }

        feed.Interrupted();
    }

    private async Task ListenAsync(CancellationToken cancellationToken)
    {
        // Eigene Verbindung ausserhalb des Pools; KeepAlive erkennt eine still abgerissene Verbindung.
        var builder = new NpgsqlConnectionStringBuilder(settings.ConnectionString) { Pooling = false, KeepAlive = 30 };
        await using var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        connection.Notification += (_, args) => Handle(args.Payload);
        await using (var listen = new NpgsqlCommand($"LISTEN {Channel}", connection))
        {
            await listen.ExecuteNonQueryAsync(cancellationToken);
        }

        feed.Listening();
        _retry = _firstRetry;
        while (!cancellationToken.IsCancellationRequested)
        {
            await connection.WaitAsync(cancellationToken);
        }
    }

    private async Task<bool> WaitAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(_retry, time, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }

        _retry = TimeSpan.FromTicks(Math.Min(_retry.Ticks * 2, _maxRetry.Ticks));
        return true;
    }

    /// <summary>Inhalt der Meldung: <c>Konto-ID:Nummer</c>. Unlesbares wird ignoriert.</summary>
    private void Handle(string payload)
    {
        var parts = payload.Split(':');
        if (parts.Length == 2
            && Guid.TryParse(parts[0], out var ownerId)
            && long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            feed.Publish(ownerId, number);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Listening for change notifications failed: {Error}")]
    private partial void LogListenFailed(string error);
}
