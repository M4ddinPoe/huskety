using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Sync;
using Huskety.Contracts;

namespace Huskety.App.Application.Ai;

internal sealed class AiAccessService(ISyncCredentials credentials, IAiApi api) : IAiAccessService
{
    public async Task<AiResult> LoadAsync(CancellationToken cancellationToken)
    {
        if (await credentials.GetAsync(cancellationToken) is not { } access)
        {
            return new AiResult(AiStatus.Offline, null);
        }

        var result = await api.GetAiAsync(access.Server, access.Token, cancellationToken);
        return result.IsSuccess && result.Value is { } value
            ? new AiResult(AiStatus.Success, ToDto(value))
            : new AiResult(await StatusOfAsync(access, result.Failure, cancellationToken), null);
    }

    public async Task<AiResult> SaveAsync(AiInput input, CancellationToken cancellationToken)
    {
        if (AiInputRules.Validate(input) is { } invalid)
        {
            return new AiResult(invalid, null);
        }

        if (await credentials.GetAsync(cancellationToken) is not { } access)
        {
            return new AiResult(AiStatus.Offline, null);
        }

        var result = await api.PutAiAsync(access.Server, access.Token, AiInputRules.ToRequest(input), cancellationToken);
        return result.IsSuccess && result.Value is { } value
            ? new AiResult(AiStatus.Success, ToDto(value))
            : new AiResult(await StatusOfAsync(access, result.Failure, cancellationToken), null);
    }

    public async Task<AiResult> TestAsync(AiInput input, CancellationToken cancellationToken)
    {
        // Erst speichern: getestet wird, was der Nutzer gerade eingegeben hat. Ohne Eingaben gilt der Zugang des Admins.
        var saved = input.IsEmpty ? new AiResult(AiStatus.Success, null) : await SaveAsync(input, cancellationToken);
        if (saved.Status != AiStatus.Success)
        {
            return saved;
        }

        if (await credentials.GetAsync(cancellationToken) is not { } access)
        {
            return saved with { Status = AiStatus.Offline };
        }

        var result = await api.TestAiAsync(access.Server, access.Token, cancellationToken);
        return saved with { Status = result.IsSuccess ? AiStatus.Success : await StatusOfAsync(access, result.Failure, cancellationToken) };
    }

    public async Task<AiResult> DeleteAsync(CancellationToken cancellationToken)
    {
        if (await credentials.GetAsync(cancellationToken) is not { } access)
        {
            return new AiResult(AiStatus.Offline, null);
        }

        var result = await api.DeleteAiAsync(access.Server, access.Token, cancellationToken);

        // Schon entfernt (etwa von einem anderen Geraet) ist auch ein Erfolg. Danach neu laden: es gilt nun ein anderer Zugang.
        if (!result.IsSuccess && result.Failure != ApiFailure.NotFound)
        {
            return new AiResult(await StatusOfAsync(access, result.Failure, cancellationToken), null);
        }

        // Scheitert nur das Neuladen, ist der eigene Zugang trotzdem weg; die Quelle steht dann bis zum naechsten Laden auf "keiner".
        var reloaded = await LoadAsync(cancellationToken);
        return new AiResult(AiStatus.Success, reloaded.Access ?? new AiAccessDto(string.Empty, string.Empty, false, false, AiSource.None));
    }

    internal static AiSource SourceOf(string? source) => source switch
    {
        AiSources.Own => AiSource.Own,
        AiSources.Admin => AiSource.Admin,
        _ => AiSource.None,
    };

    private static AiAccessDto ToDto(AccountAiResponse value) => new(
        value.BaseUrl ?? string.Empty, value.Model ?? string.Empty, value.BaseUrl is not null, value.HasKey, SourceOf(value.Source));

    private async Task<AiStatus> StatusOfAsync(SyncCredentials access, ApiFailure failure, CancellationToken cancellationToken)
    {
        if (failure == ApiFailure.Unauthorized && !await credentials.ExpireAsync(access, cancellationToken))
        {
            // Inzwischen andere Sitzung: das 401 gehoert zur frueheren Anmeldung, die aktuelle bleibt ohne Meldung.
            return AiStatus.Offline;
        }

        return failure switch
        {
            ApiFailure.Network => AiStatus.Offline,
            ApiFailure.Unauthorized => AiStatus.SessionExpired,
            ApiFailure.NotFound => AiStatus.NotConfigured,
            ApiFailure.OwnAiDisabled => AiStatus.OwnDisabled,
            ApiFailure.OutboundBlocked => AiStatus.Blocked,
            ApiFailure.AiUnauthorized => AiStatus.Unauthorized,
            ApiFailure.AiUnreachable => AiStatus.Unreachable,
            _ => AiStatus.Failed,
        };
    }
}
