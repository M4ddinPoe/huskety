using System.Text.Json;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Application.Sync;
using Huskety.Contracts.Export;

namespace Huskety.App.Application.Export;

internal sealed class ExportService(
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
        var (export, status) = account.State switch
        {
            AccountState.LocalOnly => (await local.ReadAsync(time.GetUtcNow(), cancellationToken), ExportStatus.Ready),
            AccountState.SessionExpired => (null, ExportStatus.SessionExpired),
            _ => await DownloadAsync(cancellationToken),
        };
        if (export is null)
        {
            return ExportOutcome.Failure(status);
        }

        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        return new ExportOutcome(ExportStatus.Ready, ExportFormat.FileName(today), JsonSerializer.SerializeToUtf8Bytes(export, _json));
    }

    private async Task<(HusketyExport? Export, ExportStatus Status)> DownloadAsync(CancellationToken cancellationToken)
    {
        if (await credentials.GetAsync(cancellationToken) is not { } access)
        {
            return (null, ExportStatus.SessionExpired);
        }

        var result = await api.ExportAsync(access.Server, access.Token, cancellationToken);
        if (result.IsSuccess && result.Value is { } export)
        {
            return IsKnownFormat(export) ? (export, ExportStatus.Ready) : (null, ExportStatus.Failed);
        }

        if (result.Failure == ApiFailure.Unauthorized)
        {
            await credentials.ExpireAsync(cancellationToken);
        }

        return (null, result.Failure switch
        {
            ApiFailure.Network => ExportStatus.Offline,
            ApiFailure.Unauthorized => ExportStatus.SessionExpired,
            _ => ExportStatus.Failed,
        });
    }

    /// <summary>Nur ein Export, den die App versteht, wird gespeichert; Listen fehlen nie (der Eingang ist immer dabei).</summary>
    private static bool IsKnownFormat(HusketyExport export) =>
        export.Format == ExportFormat.Name
        && export.FormatVersion == ExportFormat.Version
        && export.Folders is not null
        && export.Lists is not null
        && export.Tasks is not null;
}
