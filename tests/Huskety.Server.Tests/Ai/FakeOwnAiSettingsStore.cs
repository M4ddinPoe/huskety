using Huskety.Domain.Ai;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Tests.Ai;

/// <summary>Eigene KI-Zugaenge im Speicher, verhaelt sich beim Schluessel wie der echte Speicher.</summary>
internal sealed class FakeOwnAiSettingsStore : IOwnAiSettingsStore
{
    public Dictionary<Guid, OwnAiSettings> Stored { get; } = [];

    public Task<OwnAiSettings?> FindAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Stored.GetValueOrDefault(userId));

    public Task UpsertAsync(OwnAiSettings settings, bool keepKey, CancellationToken cancellationToken)
    {
        var oldKey = Stored.GetValueOrDefault(settings.UserId)?.ProtectedKey;
        Stored[settings.UserId] = settings;
        if (keepKey)
        {
            settings.ChangeKey(oldKey);
        }

        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult(Stored.Remove(userId));
}
