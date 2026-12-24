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
    private static readonly TimeSpan _retryDelay = TimeSpan.FromSeconds(2);

    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        await WaitForDatabaseAsync(cancellationToken);
        try
        {
            await MigrateUnderLockAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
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
            catch (NpgsqlException exception) when (exception.IsTransient && time.GetUtcNow() < deadline)
            {
                LogDatabaseNotReady(exception.Message);
                await Task.Delay(_retryDelay, time, cancellationToken);
            }
            catch (NpgsqlException exception)
            {
                throw new StartupException(
                    $"Die Datenbank ist nicht erreichbar ({exception.GetType().Name}): {exception.Message}",
                    exception);
            }
        }
    }

    private async Task MigrateUnderLockAsync(CancellationToken cancellationToken)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_lock({_advisoryLockKey})", cancellationToken);
            await db.Database.MigrateAsync(cancellationToken);
        }
        finally
        {
            await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_unlock({_advisoryLockKey})", CancellationToken.None);
            await db.Database.CloseConnectionAsync();
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Datenbank noch nicht bereit, neuer Versuch folgt: {Reason}")]
    private partial void LogDatabaseNotReady(string reason);
}
