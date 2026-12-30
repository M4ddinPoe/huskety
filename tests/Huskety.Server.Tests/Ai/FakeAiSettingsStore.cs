using Huskety.Domain.Ai;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Tests.Ai;

/// <summary>KI-Anbieter im Speicher, verhaelt sich beim Schluessel wie der echte Speicher.</summary>
internal sealed class FakeAiSettingsStore : IAiSettingsStore
{
    public AiSettings? Stored { get; set; }

    public Task<AiSettings?> FindAsync(CancellationToken cancellationToken) => Task.FromResult(Stored);

    public Task UpsertAsync(AiSettings settings, bool keepKey, CancellationToken cancellationToken)
    {
        var oldKey = Stored?.ProtectedKey;
        Stored = settings;
        if (keepKey)
        {
            Stored.ChangeKey(oldKey);
        }

        return Task.CompletedTask;
    }

    public Task RemoveKeyAsync(CancellationToken cancellationToken)
    {
        Stored?.ChangeKey(null);
        return Task.CompletedTask;
    }
}
