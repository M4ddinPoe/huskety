using Huskety.App.Application.Ai;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Settings;

/// <summary>Verstaendliche Meldung je Ergebnis und Anzeige, welcher KI-Zugang gilt.</summary>
internal static class AiTexts
{
    public static string MessageFor(AiStatus status) => status switch
    {
        AiStatus.Offline => Strings.AccountOffline,
        AiStatus.SessionExpired => Strings.SessionExpiredTitle,
        AiStatus.NotConfigured => Strings.AiErrorNotConfigured,
        AiStatus.InvalidBaseUrl => Strings.AiErrorBaseUrl,
        AiStatus.InvalidModel => Strings.AiErrorModel,
        AiStatus.InvalidKey => Strings.AiErrorKey,
        AiStatus.OwnDisabled => Strings.AiErrorOwnDisabled,
        AiStatus.Blocked => Strings.AiErrorBlocked,
        AiStatus.Unauthorized => Strings.AiErrorUnauthorized,
        AiStatus.Unreachable => Strings.AiErrorUnreachable,
        _ => Strings.AccountActionFailed,
    };

    public static string SourceText(AiSource source) => source switch
    {
        AiSource.Own => Strings.AiSourceOwn,
        AiSource.Admin => Strings.AiSourceAdmin,
        _ => Strings.AiSourceNone,
    };
}
