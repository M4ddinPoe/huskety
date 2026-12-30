using System.Globalization;
using Huskety.App.Application.Scan;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Scan;

/// <summary>Verstaendliche Meldung je Ergebnis eines Scans; uebersetzt wird anhand des Status, nie anhand von Text des Servers.</summary>
internal static class ScanTexts
{
    public static string MessageFor(ScanStatus status, TimeSpan? retryAfter = null) => status switch
    {
        ScanStatus.LocalMode => Strings.ScanLocalMode,
        ScanStatus.Offline => Strings.ScanOffline,
        ScanStatus.SessionExpired => Strings.SessionExpiredDetail,
        ScanStatus.NotConfigured => Strings.ScanNotConfigured,
        ScanStatus.ImageUnreadable => Strings.ScanImageUnreadable,
        ScanStatus.ImageTooLarge => Strings.ScanImageTooLarge,
        ScanStatus.UnsupportedImage => Strings.ScanUnsupportedImage,
        ScanStatus.LimitReached => LimitText(retryAfter),
        ScanStatus.Blocked => Strings.ScanBlocked,
        ScanStatus.AiUnauthorized => Strings.ScanAiUnauthorized,
        ScanStatus.AiUnreachable => Strings.ScanAiUnreachable,
        _ => Strings.ScanFailed,
    };

    /// <summary>Ohne, im lokalen Modus oder ohne KI-Zugang ist das ein Hinweis, kein Fehler: Der Nutzer hat nichts falsch gemacht.</summary>
    public static bool IsHint(ScanStatus status) =>
        status is ScanStatus.LocalMode or ScanStatus.Offline or ScanStatus.NotConfigured;

    private static string LimitText(TimeSpan? retryAfter) => retryAfter is { } wait && wait > TimeSpan.Zero
        ? string.Format(CultureInfo.CurrentCulture, Strings.ScanLimitMinutes, Math.Max(1, (int)Math.Ceiling(wait.TotalMinutes)))
        : Strings.ScanLimit;
}
