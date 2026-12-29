using Huskety.Contracts;
using Huskety.Domain.Accounts;

namespace Huskety.App.Application.Ntfy;

/// <summary>Prueft die Eingaben mit denselben Regeln wie der Server und baut daraus die Anfrage.</summary>
internal static class NtfyInputRules
{
    /// <summary>Der erste Fehler der Eingaben, <c>null</c>, wenn sie gespeichert werden koennen.</summary>
    public static NtfyStatus? Validate(NtfyInput input)
    {
        var serverUrl = input.ServerUrl.Trim();
        if (serverUrl.Length > 0 && !NtfySettings.IsValidServerUrl(serverUrl))
        {
            return NtfyStatus.InvalidServerUrl;
        }

        if (!NtfySettings.IsValidTopic(input.Topic.Trim()))
        {
            return NtfyStatus.InvalidTopic;
        }

        return input.RemoveToken || input.Token.Length == 0 || IsValidToken(input.Token) ? null : NtfyStatus.InvalidToken;
    }

    /// <summary>Leere Adresse heisst Standardadresse; leeres Token behaelt das gespeicherte, eine leere Zeichenkette entfernt es.</summary>
    public static NtfySettingsRequest ToRequest(NtfyInput input)
    {
        var serverUrl = input.ServerUrl.Trim();
        string? token = input.RemoveToken ? string.Empty : input.Token.Length > 0 ? input.Token : null;
        return new NtfySettingsRequest(serverUrl.Length > 0 ? serverUrl : null, input.Topic.Trim(), token, input.HideTitle);
    }

    // Das Token geht als HTTP-Header hinaus, darf also keine Leer- oder Steuerzeichen enthalten (wie auf dem Server).
    private static bool IsValidToken(string token) =>
        token.Length <= NtfySettings.MaxTokenLength && token.All(c => c is > ' ' and < '\u007f');
}
