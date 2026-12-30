using Huskety.Contracts;
using Huskety.Domain.Ai;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Ai;

/// <summary>Prueft einen eigenen KI-Zugang, bevor er gespeichert wird. Dieselben Regeln wie beim Zugang des Admins.</summary>
internal static class AccountAiRules
{
    public static FieldErrors Validate(string? baseUrl, string? model, string? apiKey)
    {
        var errors = new FieldErrors();
        if (!AiSettings.IsValidBaseUrl(baseUrl))
        {
            errors.Add("baseUrl", "Must be an absolute http or https address without credentials, query or fragment.");
        }

        if (!AiSettings.IsValidModel(model))
        {
            errors.Add("model", $"Required, at most {AiSettings.MaxModelLength} characters without whitespace.");
        }

        if (apiKey is { Length: > 0 } && !AiSettings.IsValidKey(apiKey))
        {
            errors.Add("apiKey", $"Must be at most {AiSettings.MaxKeyLength} characters without whitespace.");
        }

        return errors;
    }

    /// <summary>Wie auf der Verwaltungsseite: Leerraum aussen und ein abschliessender Schraegstrich fallen weg.</summary>
    public static AccountAiRequest Normalize(AccountAiRequest request) => new(
        request.BaseUrl?.Trim().TrimEnd('/'),
        request.Model?.Trim(),
        request.ApiKey?.Trim());
}
