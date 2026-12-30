using Huskety.Domain.Ai;
using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class OwnAiSettingsStore(HusketyDbContext db) : IOwnAiSettingsStore
{
    public Task<OwnAiSettings?> FindAsync(Guid userId, CancellationToken cancellationToken) =>
        db.OwnAiSettings.AsNoTracking().FirstOrDefaultAsync(settings => settings.UserId == userId, cancellationToken);

    // Ein Befehl statt Lesen und Schreiben: Zwei gleichzeitige erste PUTs ergeben so keinen Schluesselkonflikt.
    public Task UpsertAsync(OwnAiSettings settings, bool keepKey, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO own_ai_settings (user_id, base_url, model, protected_key, updated_at)
            VALUES ({settings.UserId}, {settings.BaseUrl}, {settings.Model}, {settings.ProtectedKey}, {settings.UpdatedAt})
            ON CONFLICT (user_id) DO UPDATE SET
                base_url = EXCLUDED.base_url,
                model = EXCLUDED.model,
                protected_key = CASE WHEN {keepKey} THEN own_ai_settings.protected_key ELSE EXCLUDED.protected_key END,
                updated_at = EXCLUDED.updated_at
            """,
            cancellationToken);

    public async Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.OwnAiSettings.Where(settings => settings.UserId == userId).ExecuteDeleteAsync(cancellationToken) > 0;
}
