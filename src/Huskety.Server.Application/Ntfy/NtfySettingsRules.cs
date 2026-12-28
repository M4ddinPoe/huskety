using Huskety.Contracts;
using Huskety.Domain.Accounts;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Ntfy;

/// <summary>Prueft eine ntfy-Anbindung, bevor sie gespeichert wird.</summary>
internal static class NtfySettingsRules
{
    public static FieldErrors Validate(NtfySettingsRequest request, bool hasDefaultUrl)
    {
        var errors = new FieldErrors();
        if (request.ServerUrl is null && !hasDefaultUrl)
        {
            errors.Add("serverUrl", "Required, this server has no default ntfy address.");
        }
        else if (request.ServerUrl is not null && !NtfySettings.IsValidServerUrl(request.ServerUrl))
        {
            errors.Add("serverUrl", "Must be an absolute http or https address without credentials, query or fragment.");
        }

        if (!NtfySettings.IsValidTopic(request.Topic))
        {
            errors.Add("topic", $"Must be 1 to {NtfySettings.MaxTopicLength} letters, digits, '-' or '_'.");
        }

        if (request.Token is { Length: > 0 } token && !IsValidToken(token))
        {
            errors.Add("token", $"Must be at most {NtfySettings.MaxTokenLength} visible ASCII characters.");
        }

        return errors;
    }

    // Das Token geht als HTTP-Header hinaus, darf also keine Leer- oder Steuerzeichen enthalten.
    private static bool IsValidToken(string token) =>
        token.Length <= NtfySettings.MaxTokenLength && token.All(c => c is > ' ' and < '\u007f');
}
