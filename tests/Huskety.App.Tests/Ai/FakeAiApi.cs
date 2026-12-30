using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Tests.Ai;

/// <summary>KI-Endpunkte des Kontos im Speicher, mit einstellbaren Fehlern je Aufruf.</summary>
internal sealed class FakeAiApi : IAiApi
{
    /// <summary>Der eigene Zugang, null ohne eigenen Zugang.</summary>
    public AccountAiResponse? Stored { get; set; }

    /// <summary>Der Admin hat einen Zugang fuer alle hinterlegt.</summary>
    public bool AdminConfigured { get; set; }

    public ApiFailure GetFailure { get; set; } = ApiFailure.None;

    public ApiFailure PutFailure { get; set; } = ApiFailure.None;

    public ApiFailure DeleteFailure { get; set; } = ApiFailure.None;

    public ApiFailure TestFailure { get; set; } = ApiFailure.None;

    public List<AccountAiRequest> Puts { get; } = [];

    public List<string> Calls { get; } = [];

    /// <summary>Haelt das Laden mit dem Stand vom Aufruf an, bis der Test es freigibt; null laedt sofort.</summary>
    public TaskCompletionSource? GetGate { get; set; }

    public async Task<ApiResult<AccountAiResponse>> GetAiAsync(Uri server, string token, CancellationToken cancellationToken)
    {
        Calls.Add("get");
        var current = Current();
        if (GetGate is { } gate)
        {
            await gate.Task;
        }

        return GetFailure == ApiFailure.None
            ? new ApiResult<AccountAiResponse>(current, ApiFailure.None)
            : new ApiResult<AccountAiResponse>(null, GetFailure);
    }

    public Task<ApiResult<AccountAiResponse>> PutAiAsync(
        Uri server, string token, AccountAiRequest request, CancellationToken cancellationToken)
    {
        Calls.Add("put");
        Puts.Add(request);
        if (PutFailure != ApiFailure.None)
        {
            return Task.FromResult(new ApiResult<AccountAiResponse>(null, PutFailure));
        }

        var hasKey = request.ApiKey switch
        {
            null => Stored?.HasKey ?? false,
            { Length: 0 } => false,
            _ => true,
        };
        Stored = new AccountAiResponse(request.BaseUrl, request.Model, hasKey, AiSources.Own);
        return Task.FromResult(new ApiResult<AccountAiResponse>(Current(), ApiFailure.None));
    }

    public Task<ApiResult<bool>> DeleteAiAsync(Uri server, string token, CancellationToken cancellationToken)
    {
        Calls.Add("delete");
        if (DeleteFailure == ApiFailure.None && Stored is null)
        {
            return Task.FromResult(new ApiResult<bool>(false, ApiFailure.NotFound));
        }

        if (DeleteFailure == ApiFailure.None)
        {
            Stored = null;
        }

        return Task.FromResult(new ApiResult<bool>(DeleteFailure == ApiFailure.None, DeleteFailure));
    }

    public Task<ApiResult<bool>> TestAiAsync(Uri server, string token, CancellationToken cancellationToken)
    {
        Calls.Add("test");
        var failure = TestFailure == ApiFailure.None && Stored is null && !AdminConfigured ? ApiFailure.NotFound : TestFailure;
        return Task.FromResult(new ApiResult<bool>(failure == ApiFailure.None, failure));
    }

    private AccountAiResponse Current()
    {
        var source = Stored is not null ? AiSources.Own : AdminConfigured ? AiSources.Admin : AiSources.None;
        return (Stored ?? new AccountAiResponse(null, null, false, source)) with { Source = source };
    }
}
