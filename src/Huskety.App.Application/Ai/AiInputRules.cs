using Huskety.Contracts;
using Huskety.Domain.Ai;

namespace Huskety.App.Application.Ai;

/// <summary>Prueft die Eingaben mit denselben Regeln wie der Server und baut daraus die Anfrage.</summary>
internal static class AiInputRules
{
    /// <summary>Der erste Fehler der Eingaben, <c>null</c>, wenn sie gespeichert werden koennen.</summary>
    public static AiStatus? Validate(AiInput input)
    {
        if (!AiSettings.IsValidBaseUrl(NormalizeBaseUrl(input.BaseUrl)))
        {
            return AiStatus.InvalidBaseUrl;
        }

        if (!AiSettings.IsValidModel(input.Model.Trim()))
        {
            return AiStatus.InvalidModel;
        }

        var key = input.ApiKey.Trim();
        return key.Length == 0 || AiSettings.IsValidKey(key) ? null : AiStatus.InvalidKey;
    }

    /// <summary>Leerer Schluessel behaelt den gespeicherten (<c>null</c> in der Anfrage).</summary>
    public static AccountAiRequest ToRequest(AiInput input)
    {
        var key = input.ApiKey.Trim();
        return new AccountAiRequest(NormalizeBaseUrl(input.BaseUrl), input.Model.Trim(), key.Length > 0 ? key : null);
    }

    // Wie auf dem Server: Leerraum aussen und ein abschliessender Schraegstrich fallen weg.
    private static string NormalizeBaseUrl(string baseUrl) => baseUrl.Trim().TrimEnd('/');
}
