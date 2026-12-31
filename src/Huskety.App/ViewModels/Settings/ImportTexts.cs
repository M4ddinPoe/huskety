using Huskety.App.Application.Import;
using Huskety.App.Resources;
using Huskety.Contracts.Export;

namespace Huskety.App.ViewModels.Settings;

/// <summary>Verstaendliche Meldung je Ergebnis des Imports.</summary>
internal static class ImportTexts
{
    public static string SuccessText(ImportResponse counts) => Strings.Format(
        nameof(Strings.ImportDone),
        counts.Folders.Imported,
        counts.Lists.Imported,
        counts.Tasks.Imported,
        counts.Folders.Skipped,
        counts.Lists.Skipped,
        counts.Tasks.Skipped);

    public static string MessageFor(ImportStatus status) => status switch
    {
        ImportStatus.Invalid => Strings.ImportInvalid,
        ImportStatus.UnsupportedVersion => Strings.ImportVersion,
        ImportStatus.TooLarge => Strings.ImportTooLarge,
        ImportStatus.Offline => Strings.ImportOffline,
        ImportStatus.SessionExpired => Strings.ImportSessionExpired,
        ImportStatus.PasswordChangeRequired => Strings.AccountPasswordChangeRequired,
        _ => Strings.ImportFailed,
    };
}
