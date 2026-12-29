using Huskety.App.Application.Ntfy;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Settings;

/// <summary>Verstaendliche Meldung je Ergebnis, auch fuer den letzten Fehler des Versands.</summary>
internal static class NtfyTexts
{
    public static string MessageFor(NtfyStatus status) => status switch
    {
        NtfyStatus.Offline => Strings.AccountOffline,
        NtfyStatus.SessionExpired => Strings.SessionExpiredTitle,
        NtfyStatus.NotConfigured => Strings.NtfyErrorNotConfigured,
        NtfyStatus.InvalidServerUrl => Strings.NtfyErrorServerUrl,
        NtfyStatus.ServerUrlRequired => Strings.NtfyErrorServerUrlRequired,
        NtfyStatus.InvalidTopic => Strings.NtfyErrorTopic,
        NtfyStatus.InvalidToken => Strings.NtfyErrorToken,
        NtfyStatus.Blocked => Strings.NtfyErrorBlocked,
        NtfyStatus.Unauthorized => Strings.NtfyErrorUnauthorized,
        NtfyStatus.Unreachable => Strings.NtfyErrorUnreachable,
        _ => Strings.AccountActionFailed,
    };
}
