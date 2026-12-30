using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Ai;

internal sealed class AiProviderResolver(IAiSettingsStore store, ISecretProtector protector) : IAiProviderResolver
{
    /// <summary>
    /// Der Anbieter des Admins, sobald ein Modell gespeichert ist. Laesst sich ein gespeicherter Schluessel nicht mehr
    /// entschluesseln, gibt es keinen Anbieter, statt ohne Schluessel zu senden.
    /// </summary>
    public async Task<AiProvider?> ResolveAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (await store.FindAsync(cancellationToken) is not { } settings)
        {
            return null;
        }

        if (settings.ProtectedKey is null)
        {
            return new AiProvider(new Uri(settings.BaseUrl, UriKind.Absolute), settings.Model, null);
        }

        return protector.Unprotect(settings.ProtectedKey) is { } key
            ? new AiProvider(new Uri(settings.BaseUrl, UriKind.Absolute), settings.Model, key)
            : null;
    }
}
