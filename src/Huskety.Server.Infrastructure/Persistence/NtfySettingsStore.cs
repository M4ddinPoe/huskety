using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class NtfySettingsStore(HusketyDbContext db) : INtfySettingsStore
{
    public Task<NtfySettings?> FindAsync(Guid userId, CancellationToken cancellationToken) =>
        db.NtfySettings.AsNoTracking().FirstOrDefaultAsync(settings => settings.UserId == userId, cancellationToken);

    // Ein Befehl statt Lesen und Schreiben: Zwei gleichzeitige erste PUTs ergeben so keinen Schluesselkonflikt.
    public Task UpsertAsync(NtfySettings settings, bool keepToken, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO ntfy_settings (user_id, server_url, topic, protected_token, hide_title, last_error, updated_at)
            VALUES ({settings.UserId}, {settings.ServerUrl}, {settings.Topic}, {settings.ProtectedToken},
                    {settings.HideTitle}, {settings.LastError}, {settings.UpdatedAt})
            ON CONFLICT (user_id) DO UPDATE SET
                server_url = EXCLUDED.server_url,
                topic = EXCLUDED.topic,
                protected_token = CASE WHEN {keepToken} THEN ntfy_settings.protected_token ELSE EXCLUDED.protected_token END,
                hide_title = EXCLUDED.hide_title,
                last_error = EXCLUDED.last_error,
                updated_at = EXCLUDED.updated_at
            """,
            cancellationToken);

    public async Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.NtfySettings.Where(settings => settings.UserId == userId).ExecuteDeleteAsync(cancellationToken) > 0;

    public Task RecordErrorAsync(Guid userId, string? problemType, CancellationToken cancellationToken) =>
        db.NtfySettings
            .Where(settings => settings.UserId == userId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(settings => settings.LastError, problemType), cancellationToken);
}
