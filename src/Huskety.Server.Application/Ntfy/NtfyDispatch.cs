using Huskety.Contracts;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Configuration;

namespace Huskety.Server.Application.Ntfy;

/// <summary>Gemeinsamer Versand fuer Testnachricht und Erinnerungen: Adresse, Token und Fehlerart.</summary>
internal sealed class NtfyDispatch(ISecretProtector protector, INtfyClient client, HusketySettings settings)
{
    /// <summary>Die eigene Adresse des Kontos, sonst die Standardadresse des Servers, sonst <c>null</c>.</summary>
    public Uri? EffectiveUrl(string? serverUrl) =>
        serverUrl is { } own ? new Uri(own, UriKind.Absolute) : settings.NtfyDefaultUrl;

    /// <summary>
    /// Sendet mit dem entschluesselten Token. Laesst sich ein gespeichertes Token nicht mehr entschluesseln (Schluessel verloren),
    /// wird nichts ohne Token gesendet.
    /// </summary>
    public Task<NtfySendResult> SendAsync(string? protectedToken, NtfyMessage message, CancellationToken cancellationToken)
    {
        if (protectedToken is null)
        {
            return client.SendAsync(message, cancellationToken);
        }

        return protector.Unprotect(protectedToken) is { } token
            ? client.SendAsync(message with { Token = token }, cancellationToken)
            : Task.FromResult(NtfySendResult.Unauthorized);
    }

    /// <summary>Der Problem-Type, der als letzter Fehler der Anbindung gespeichert wird, <c>null</c> nach Erfolg.</summary>
    public static string? ErrorOf(NtfySendResult result) => result switch
    {
        NtfySendResult.Sent => null,
        NtfySendResult.Unauthorized => ProblemTypes.NtfyUnauthorized,
        NtfySendResult.Blocked => ProblemTypes.OutboundBlocked,
        _ => ProblemTypes.NtfyUnreachable,
    };
}
