using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Startup;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Huskety.Server.Infrastructure.Persistence;

/// <summary>
/// Wartet auf PostgreSQL und wendet die Migrationen unter einer Advisory Lock an, damit auch ein
/// versehentlich doppelt gestarteter Container nichts durcheinanderbringt.
/// </summary>
internal sealed partial class PostgresMigrator(
    HusketyDbContext db,
    TimeProvider time,
    ILogger<PostgresMigrator> logger) : IDatabaseMigrator
{
    private const long _advisoryLockKey = 0x4855534B45545931; // "HUSKETY1"
    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan _lockWaitLimit = TimeSpan.FromSeconds(120);
    private static readonly TimeSpan _retryDelay = TimeSpan.FromSeconds(2);

    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        await WaitForDatabaseAsync(cancellationToken);
        try
        {
            await MigrateUnderLockAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not (OperationCanceledException or StartupException))
        {
            throw new StartupException(
                $"Die Datenbankmigration ist fehlgeschlagen ({exception.GetType().Name}): {exception.Message}",
                exception);
        }
    }

    private async Task WaitForDatabaseAsync(CancellationToken cancellationToken)
    {
        var deadline = time.GetUtcNow() + _waitLimit;
        while (true)
        {
            try
            {
                await db.Database.OpenConnectionAsync(cancellationToken);
                await db.Database.CloseConnectionAsync();
                return;
            }
            catch (Exception exception) when (IsTransient(exception) && time.GetUtcNow() < deadline)
            {
                LogDatabaseNotReady(Unwrap(exception).Message);
                await Task.Delay(_retryDelay, time, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                var cause = Unwrap(exception);
                throw new StartupException(
                    $"Die Datenbank ist nicht erreichbar ({cause.GetType().Name}): {cause.Message}",
                    exception);
            }
        }
    }

    private static bool IsTransient(Exception exception) => Unwrap(exception) is NpgsqlException { IsTransient: true };

    /// <summary>EF Core verpackt voruebergehende Verbindungsfehler in eine InvalidOperationException.</summary>
    private static Exception Unwrap(Exception exception) =>
        exception is InvalidOperationException { InnerException: NpgsqlException inner } ? inner : exception;

    private async Task MigrateUnderLockAsync(CancellationToken cancellationToken)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await AcquireLockAsync(cancellationToken);
            try
            {
                await db.Database.MigrateAsync(cancellationToken);
            }
            finally
            {
                await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_unlock({_advisoryLockKey})", CancellationToken.None);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    /// <summary>Versucht die Lock wiederholt, statt endlos zu blockieren, falls eine andere Instanz haengt.</summary>
    private async Task AcquireLockAsync(CancellationToken cancellationToken)
    {
        var deadline = time.GetUtcNow() + _lockWaitLimit;
        while (!await TryLockAsync(cancellationToken))
        {
            if (time.GetUtcNow() >= deadline)
            {
                throw new StartupException(
                    "Eine andere Huskety-Instanz haelt die Migrations-Sperre der Datenbank seit mehr als "
                    + $"{_lockWaitLimit.TotalSeconds:0} Sekunden. Bitte pruefen, ob sie haengt, und neu starten.");
            }

            await Task.Delay(_retryDelay, time, cancellationToken);
        }
    }

    private Task<bool> TryLockAsync(CancellationToken cancellationToken) =>
        db.Database
            .SqlQuery<bool>($"SELECT pg_try_advisory_lock({_advisoryLockKey}) AS \"Value\"")
            .SingleAsync(cancellationToken);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Datenbank noch nicht bereit, neuer Versuch folgt: {Reason}")]
    private partial void LogDatabaseNotReady(string reason);
}
