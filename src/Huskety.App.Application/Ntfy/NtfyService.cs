using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Sync;
using Huskety.Contracts;

namespace Huskety.App.Application.Ntfy;

internal sealed class NtfyService(ISyncCredentials credentials, INtfyApi api) : INtfyService
{
    public async Task<NtfyResult> LoadAsync(CancellationToken cancellationToken)
    {
        if (await credentials.GetAsync(cancellationToken) is not { } access)
        {
            return new NtfyResult(NtfyStatus.Offline, null);
        }

        var result = await api.GetNtfyAsync(access.Server, access.Token, cancellationToken);
        return result.IsSuccess && result.Value is { } value
            ? new NtfyResult(NtfyStatus.Success, ToDto(value))
            : new NtfyResult(await StatusOfAsync(access, result.Failure, NtfyStatus.Failed, cancellationToken), null);
    }

    public async Task<NtfyResult> SaveAsync(NtfyInput input, CancellationToken cancellationToken)
    {
        if (NtfyInputRules.Validate(input) is { } invalid)
        {
            return new NtfyResult(invalid, null);
        }

        if (await credentials.GetAsync(cancellationToken) is not { } access)
        {
            return new NtfyResult(NtfyStatus.Offline, null);
        }

        var request = NtfyInputRules.ToRequest(input);
        var result = await api.PutNtfyAsync(access.Server, access.Token, request, cancellationToken);
        if (result.IsSuccess && result.Value is { } value)
        {
            return new NtfyResult(NtfyStatus.Success, ToDto(value));
        }

        // Die Eingaben sind lokal schon geprueft: lehnt der Server trotzdem ab, fehlt die Standardadresse fuer ntfy.
        var validation = request.ServerUrl is null ? NtfyStatus.ServerUrlRequired : NtfyStatus.Failed;
        return new NtfyResult(await StatusOfAsync(access, result.Failure, validation, cancellationToken), null);
    }

    public async Task<NtfyResult> TestAsync(NtfyInput input, CancellationToken cancellationToken)
    {
        // Erst speichern: getestet wird, was der Nutzer gerade eingegeben hat, nicht ein aelterer Stand.
        var saved = await SaveAsync(input, cancellationToken);
        if (saved.Status != NtfyStatus.Success)
        {
            return saved;
        }

        if (await credentials.GetAsync(cancellationToken) is not { } access)
        {
            return saved with { Status = NtfyStatus.Offline };
        }

        var result = await api.TestNtfyAsync(access.Server, access.Token, cancellationToken);
        var status = result.IsSuccess
            ? NtfyStatus.Success
            : await StatusOfAsync(access, result.Failure, NtfyStatus.ServerUrlRequired, cancellationToken);

        // Der Server merkt sich das Ergebnis als letzten Fehler; neu laden, damit die Anzeige dazu passt.
        var reloaded = await LoadAsync(cancellationToken);
        return new NtfyResult(status, reloaded.Settings ?? saved.Settings);
    }

    public async Task<NtfyStatus> DeleteAsync(CancellationToken cancellationToken)
    {
        if (await credentials.GetAsync(cancellationToken) is not { } access)
        {
            return NtfyStatus.Offline;
        }

        var result = await api.DeleteNtfyAsync(access.Server, access.Token, cancellationToken);

        // Schon entfernt (etwa von einem anderen Geraet) ist auch ein Erfolg.
        return result.IsSuccess || result.Failure == ApiFailure.NotFound
            ? NtfyStatus.Success
            : await StatusOfAsync(access, result.Failure, NtfyStatus.Failed, cancellationToken);
    }

    /// <summary>Der Problem-Type des letzten Versands, wie der Server ihn speichert.</summary>
    internal static NtfyStatus? ErrorOf(string? problemType) => problemType switch
    {
        null => null,
        ProblemTypes.NtfyUnauthorized => NtfyStatus.Unauthorized,
        ProblemTypes.NtfyUnreachable => NtfyStatus.Unreachable,
        ProblemTypes.OutboundBlocked => NtfyStatus.Blocked,
        _ => NtfyStatus.Failed,
    };

    private static NtfySettingsDto ToDto(NtfySettingsResponse value) => new(
        value.ServerUrl ?? string.Empty, value.EffectiveServerUrl, value.Topic, value.HasToken, value.HideTitle, ErrorOf(value.LastError));

    private async Task<NtfyStatus> StatusOfAsync(
        SyncCredentials access, ApiFailure failure, NtfyStatus validation, CancellationToken cancellationToken)
    {
        if (failure == ApiFailure.Unauthorized && !await credentials.ExpireAsync(access, cancellationToken))
        {
            // Inzwischen andere Sitzung: das 401 gehoert zur frueheren Anmeldung, die aktuelle bleibt ohne Meldung.
            return NtfyStatus.Offline;
        }

        return failure switch
        {
            ApiFailure.Network => NtfyStatus.Offline,
            ApiFailure.Unauthorized => NtfyStatus.SessionExpired,
            ApiFailure.NotFound => NtfyStatus.NotConfigured,
            ApiFailure.Validation => validation,
            ApiFailure.OutboundBlocked => NtfyStatus.Blocked,
            ApiFailure.NtfyUnauthorized => NtfyStatus.Unauthorized,
            ApiFailure.NtfyUnreachable => NtfyStatus.Unreachable,
            _ => NtfyStatus.Failed,
        };
    }
}
