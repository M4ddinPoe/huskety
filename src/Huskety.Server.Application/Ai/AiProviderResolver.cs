using Huskety.Contracts;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Ai;

internal sealed class AiProviderResolver(IAiSettingsStore adminStore, IOwnAiSettingsStore ownStore, ISecretProtector protector)
    : IAiProviderResolver
{
    /// <summary>
    /// Der eigene Zugang des Kontos, sonst der des Admins (siehe <see cref="AiProviderSelection"/>). Laesst sich ein
    /// gespeicherter Schluessel nicht mehr entschluesseln, gibt es keinen Anbieter, statt ohne Schluessel zu senden.
    /// </summary>
    public async Task<AiProvider?> ResolveAsync(Guid userId, CancellationToken cancellationToken)
    {
        var selected = await AiProviderSelection.SelectAsync(adminStore, ownStore, userId, cancellationToken);
        if (selected.Source == AiSources.None)
        {
            return null;
        }

        var baseUrl = new Uri(selected.BaseUrl, UriKind.Absolute);
        if (selected.ProtectedKey is null)
        {
            return new AiProvider(baseUrl, selected.Model, null);
        }

        return protector.Unprotect(selected.ProtectedKey) is { } key ? new AiProvider(baseUrl, selected.Model, key) : null;
    }
}
