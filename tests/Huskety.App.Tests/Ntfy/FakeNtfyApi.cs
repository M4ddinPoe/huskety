using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Tests.Ntfy;

/// <summary>ntfy-Endpunkte im Speicher, mit einstellbaren Fehlern je Aufruf.</summary>
internal sealed class FakeNtfyApi : INtfyApi
{
    public NtfySettingsResponse? Stored { get; set; }

    public ApiFailure GetFailure { get; set; } = ApiFailure.None;

    public ApiFailure PutFailure { get; set; } = ApiFailure.None;

    public ApiFailure DeleteFailure { get; set; } = ApiFailure.None;

    public ApiFailure TestFailure { get; set; } = ApiFailure.None;

    /// <summary>Was der Server nach einem fehlgeschlagenen Test als letzten Fehler speichert.</summary>
    public string? ErrorAfterTest { get; set; }

    public List<NtfySettingsRequest> Puts { get; } = [];

    public List<string> Calls { get; } = [];

    public Task<ApiResult<NtfySettingsResponse>> GetNtfyAsync(Uri server, string token, CancellationToken cancellationToken)
    {
        Calls.Add("get");
        var failure = GetFailure != ApiFailure.None ? GetFailure : Stored is null ? ApiFailure.NotFound : ApiFailure.None;
        return Task.FromResult(new ApiResult<NtfySettingsResponse>(failure == ApiFailure.None ? Stored : null, failure));
    }

    public Task<ApiResult<NtfySettingsResponse>> PutNtfyAsync(
        Uri server, string token, NtfySettingsRequest request, CancellationToken cancellationToken)
    {
        Calls.Add("put");
        Puts.Add(request);
        if (PutFailure != ApiFailure.None)
        {
            return Task.FromResult(new ApiResult<NtfySettingsResponse>(null, PutFailure));
        }

        var hasToken = request.Token switch
        {
            null => Stored?.HasToken ?? false,
            { Length: 0 } => false,
            _ => true,
        };
        Stored = new NtfySettingsResponse(
            request.ServerUrl, request.ServerUrl ?? "https://ntfy.example.org", request.Topic!, hasToken, request.HideTitle ?? false, null);
        return Task.FromResult(new ApiResult<NtfySettingsResponse>(Stored, ApiFailure.None));
    }

    public Task<ApiResult<bool>> DeleteNtfyAsync(Uri server, string token, CancellationToken cancellationToken)
    {
        Calls.Add("delete");
        if (DeleteFailure == ApiFailure.None)
        {
            Stored = null;
        }

        return Task.FromResult(new ApiResult<bool>(DeleteFailure == ApiFailure.None, DeleteFailure));
    }

    public Task<ApiResult<bool>> TestNtfyAsync(Uri server, string token, CancellationToken cancellationToken)
    {
        Calls.Add("test");
        if (Stored is not null)
        {
            Stored = Stored with { LastError = TestFailure == ApiFailure.None ? null : ErrorAfterTest };
        }

        return Task.FromResult(new ApiResult<bool>(TestFailure == ApiFailure.None, TestFailure));
    }
}
