using Huskety.Contracts;
using Huskety.Domain.Ai;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Ai;

/// <summary>
/// Der fuer ein Konto geltende KI-Zugang, noch mit verschluesseltem Schluessel. Der eigene Zugang geht vor dem des Admins,
/// zaehlt aber nur, solange der Admin eigene Zugaenge erlaubt (US-602a).
/// </summary>
internal sealed class AiProviderSelection
{
    private static readonly AiProviderSelection _none = new(AiSources.None, string.Empty, string.Empty, null);

    private AiProviderSelection(string source, string baseUrl, string model, string? protectedKey)
    {
        Source = source;
        BaseUrl = baseUrl;
        Model = model;
        ProtectedKey = protectedKey;
    }

    /// <summary><see cref="AiSources.Own"/>, <see cref="AiSources.Admin"/> oder <see cref="AiSources.None"/>.</summary>
    public string Source { get; }

    public string BaseUrl { get; }

    public string Model { get; }

    public string? ProtectedKey { get; }

    public static async Task<AiProviderSelection> SelectAsync(
        IAiSettingsStore adminStore, IOwnAiSettingsStore ownStore, Guid userId, CancellationToken cancellationToken)
    {
        var admin = await adminStore.FindAsync(cancellationToken);
        if (OwnAllowed(admin) && await ownStore.FindAsync(userId, cancellationToken) is { } own)
        {
            return new AiProviderSelection(AiSources.Own, own.BaseUrl, own.Model, own.ProtectedKey);
        }

        return admin is null ? _none : new AiProviderSelection(AiSources.Admin, admin.BaseUrl, admin.Model, admin.ProtectedKey);
    }

    /// <summary>Ohne gespeicherte Einstellungen des Admins gilt die Vorgabe: eigene Zugaenge erlaubt.</summary>
    public static bool OwnAllowed(AiSettings? admin) => admin?.AllowOwnProviders ?? true;
}
