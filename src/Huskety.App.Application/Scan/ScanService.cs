using System.Globalization;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Ai;
using Huskety.App.Application.Sync;
using Huskety.Contracts;

namespace Huskety.App.Application.Scan;

internal sealed class ScanService(ISyncCredentials credentials, IAiApi ai, IScanApi api, IScanImagePreparer preparer) : IScanService
{
    public async Task<ScanStatus> CheckAsync(CancellationToken cancellationToken)
    {
        if (await credentials.GetAsync(cancellationToken) is not { } access)
        {
            return ScanStatus.LocalMode;
        }

        var result = await ai.GetAiAsync(access.Server, access.Token, cancellationToken);
        if (result.IsSuccess && result.Value is { } value)
        {
            return AiAccessService.SourceOf(value.Source) == AiSource.None ? ScanStatus.NotConfigured : ScanStatus.Success;
        }

        return await StatusOfAsync(access, result.Failure, cancellationToken);
    }

    public async Task<ScanOutcome> ScanAsync(byte[] photo, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(photo);
        byte[]? prepared = null;
        try
        {
            // Rechenintensiv (Dekodieren, Drehen, Verkleinern), darum nicht auf dem UI-Thread.
            prepared = await Task.Run(() => preparer.Prepare(photo), cancellationToken);
            if (await credentials.GetAsync(cancellationToken) is not { } access)
            {
                return ScanOutcome.Failure(ScanStatus.LocalMode);
            }

            var result = await api.ScanAsync(access.Server, access.Token, prepared, cancellationToken);
            return result.IsSuccess && result.Value is { } response
                ? new ScanOutcome(ScanStatus.Success, ToSuggestions(response))
                : ScanOutcome.Failure(await StatusOfAsync(access, result.Failure, cancellationToken), result.RetryAfter);
        }
        catch (ScanImageException exception)
        {
            return ScanOutcome.Failure(exception.Error == ScanImageError.TooLarge ? ScanStatus.ImageTooLarge : ScanStatus.ImageUnreadable);
        }
        finally
        {
            if (prepared is not null)
            {
                Array.Clear(prepared);
            }
        }
    }

    /// <summary>Die Antwort kommt von aussen: leere Eintraege fallen weg, ein unlesbares Datum wird zu "ohne Datum".</summary>
    private static List<ScanSuggestionDto> ToSuggestions(ScanResponse response) =>
    [
        .. (response.Items ?? [])
            .Where(item => !string.IsNullOrWhiteSpace(item?.Title))
            .Select(item => new ScanSuggestionDto(item.Title.Trim(), DateOf(item.DueDate))),
    ];

    private static DateOnly? DateOf(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    private async Task<ScanStatus> StatusOfAsync(SyncCredentials access, ApiFailure failure, CancellationToken cancellationToken)
    {
        if (failure == ApiFailure.Unauthorized && !await credentials.ExpireAsync(access, cancellationToken))
        {
            // Inzwischen andere Sitzung: das 401 gehoert zur frueheren Anmeldung, die aktuelle bleibt ohne Meldung.
            return ScanStatus.Offline;
        }

        return failure switch
        {
            ApiFailure.Network => ScanStatus.Offline,
            ApiFailure.Unauthorized => ScanStatus.SessionExpired,
            ApiFailure.AiNotConfigured => ScanStatus.NotConfigured,
            ApiFailure.ImageTooLarge => ScanStatus.ImageTooLarge,
            ApiFailure.UnsupportedImage or ApiFailure.Validation => ScanStatus.UnsupportedImage,
            ApiFailure.ScanLimit or ApiFailure.Locked => ScanStatus.LimitReached,
            ApiFailure.OutboundBlocked => ScanStatus.Blocked,
            ApiFailure.AiUnauthorized => ScanStatus.AiUnauthorized,
            ApiFailure.AiUnreachable => ScanStatus.AiUnreachable,
            _ => ScanStatus.Failed,
        };
    }
}
