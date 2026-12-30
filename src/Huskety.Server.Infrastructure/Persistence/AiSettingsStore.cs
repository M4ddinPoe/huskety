using Huskety.Domain.Ai;
using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class AiSettingsStore(HusketyDbContext db) : IAiSettingsStore
{
    public Task<AiSettings?> FindAsync(CancellationToken cancellationToken) =>
        db.AiSettings.AsNoTracking().FirstOrDefaultAsync(settings => settings.Id == AiSettings.SingletonId, cancellationToken);

    // Ein Befehl statt Lesen und Schreiben: Zwei gleichzeitige erste Speichervorgaenge ergeben so keinen Schluesselkonflikt.
    public Task UpsertAsync(AiSettings settings, bool keepKey, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO ai_settings (id, base_url, model, protected_key, allow_own_providers, updated_at)
            VALUES ({settings.Id}, {settings.BaseUrl}, {settings.Model}, {settings.ProtectedKey},
                    {settings.AllowOwnProviders}, {settings.UpdatedAt})
            ON CONFLICT (id) DO UPDATE SET
                base_url = EXCLUDED.base_url,
                model = EXCLUDED.model,
                protected_key = CASE WHEN {keepKey} THEN ai_settings.protected_key ELSE EXCLUDED.protected_key END,
                allow_own_providers = EXCLUDED.allow_own_providers,
                updated_at = EXCLUDED.updated_at
            """,
            cancellationToken);

    public Task RemoveKeyAsync(CancellationToken cancellationToken) =>
        db.AiSettings
            .Where(settings => settings.Id == AiSettings.SingletonId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(settings => settings.ProtectedKey, (string?)null), cancellationToken);
}
