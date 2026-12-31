using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Ai;
using Huskety.App.Tests.Sync;

namespace Huskety.App.Tests.Ai;

public sealed class AiAccessServiceSessionTests
{
    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeAiApi _api = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LoadAsync_Unauthorized_SperrtEigeneSitzungUndMeldetAbgelaufen()
    {
        _api.GetFailure = ApiFailure.Unauthorized;
        var service = new AiAccessService(_credentials, _api);

        var result = await service.LoadAsync(Token);

        Assert.Equal(AiStatus.SessionExpired, result.Status);
        Assert.True(_credentials.Expired);
    }

    [Fact]
    public async Task LoadAsync_UnauthorizedNachAnmeldungEinerNeuenSitzung_MeldetNichtAbgelaufen()
    {
        _api.GetFailure = ApiFailure.Unauthorized;
        _api.GetGate = new TaskCompletionSource();
        var service = new AiAccessService(_credentials, _api);

        var loading = service.LoadAsync(Token);
        _credentials.SignInAs("server|ben", "token-ben");
        _api.GetGate.SetResult();
        var result = await loading;

        Assert.NotEqual(AiStatus.SessionExpired, result.Status);
        Assert.False(_credentials.Expired);
    }
}
