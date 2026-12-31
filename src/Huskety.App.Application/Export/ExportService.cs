using System.Text.Json;
using System.Text.RegularExpressions;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Application.Sync;
using Huskety.Contracts.Export;

namespace Huskety.App.Application.Export;

internal sealed partial class ExportService(
    IAccountService account,
    ISyncCredentials credentials,
    IExportApi api,
    ILocalExportSource local,
    TimeProvider time) : IExportService
{
    /// <summary>Wie die Antwort des Servers (camelCase, <c>null</c> wird geschrieben), dazu eingerueckt fuer Menschen.</summary>
    private static readonly JsonSerializerOptions _json = new(JsonSerializerOptions.Web) { WriteIndented = true };

    public async Task<ExportOutcome> PrepareAsync(CancellationToken cancellationToken)
    {
        var (export, status, serverName) = account.State switch
        {
            AccountState.LocalOnly => (await local.ReadAsync(time.GetUtcNow(), cancellationToken), ExportStatus.Ready, null),
            AccountState.SessionExpired => (null, ExportStatus.SessionExpired, null),
            _ => await DownloadAsync(cancellationToken),
        };
        if (export is null)
        {
            return ExportOutcome.Failure(status);
        }

        var fileName = serverName is not null && DatedName().IsMatch(serverName)
            ? serverName
            : ExportFormat.FileName(DateOnly.FromDateTime(time.GetLocalNow().DateTime));
        return new ExportOutcome(ExportStatus.Ready, fileName, JsonSerializer.SerializeToUtf8Bytes(export, _json));
    }

    /// <summary>Der Name des Servers (Datum in der Zeitzone des Kontos) gilt nur, wenn er dem Format aus US-701a entspricht.</summary>
    [GeneratedRegex(@"^huskety-export-\d{4}-\d{2}-\d{2}\.json$", RegexOptions.CultureInvariant)]
    private static partial Regex DatedName();

    private async Task<(HusketyExport? Export, ExportStatus Status, string? FileName)> DownloadAsync(CancellationToken cancellationToken)
    {
        if (await credentials.GetAsync(cancellationToken) is not { } access)
        {
            return (null, ExportStatus.SessionExpired, null);
        }

        var result = await api.ExportAsync(access.Server, access.Token, cancellationToken);
        if (result.IsSuccess && result.Value is { } download)
        {
            return IsKnownFormat(download.Export)
                ? (download.Export, ExportStatus.Ready, download.FileName)
                : (null, ExportStatus.Failed, null);
        }

        if (result.Failure == ApiFailure.Unauthorized && !await credentials.ExpireAsync(access, cancellationToken))
        {
            // Inzwischen andere Sitzung: das 401 gehoert zur frueheren Anmeldung, die aktuelle bleibt ohne Meldung.
            return (null, ExportStatus.Offline, null);
        }

        return (null, result.Failure switch
        {
            ApiFailure.Network => ExportStatus.Offline,
            ApiFailure.Unauthorized => ExportStatus.SessionExpired,
            _ => ExportStatus.Failed,
        }, null);
    }

    /// <summary>Nur ein Export, den die App versteht, wird gespeichert; Listen fehlen nie (der Eingang ist immer dabei).</summary>
    private static bool IsKnownFormat(HusketyExport export) =>
        export.Format == ExportFormat.Name
        && export.FormatVersion == ExportFormat.Version
        && export.Folders is not null
        && export.Lists is not null
        && export.Tasks is not null;
}
