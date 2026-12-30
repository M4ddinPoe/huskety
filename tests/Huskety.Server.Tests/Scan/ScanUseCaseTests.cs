using Huskety.Contracts;
using Huskety.Server.Application.Ai;
using Huskety.Server.Application.Scan;
using Huskety.Server.Tests.Ai;

namespace Huskety.Server.Tests.Scan;

public sealed class ScanUseCaseTests
{
    private readonly FakeAiClient _client = new();
    private readonly FakeProviderResolver _resolver = new();
    private readonly ScanThrottle _throttle = new(new AdvancingTimeProvider());

    private ScanUseCase UseCase => new(_resolver, _client, _throttle);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ScanAsync_GueltigesBild_SendetPromptUndBildUndLiefertVorschlaege()
    {
        _client.ChatResult = AiChatResult.Answered("""{"items":[{"title":"Brot","dueDate":"2027-01-15"}]}""");
        var image = TestImages.Jpeg();

        var result = await UseCase.ScanAsync(Guid.NewGuid(), image, Ct);

        Assert.Equal([new ScanItem("Brot", "2027-01-15")], result.Response!.Items);
        var (prompt, provider) = Assert.Single(_client.ChatCalls);
        Assert.Same(_resolver.Provider, provider);
        Assert.Equal(ScanImage.Jpeg, prompt.MediaType);
        Assert.Equal(image, prompt.Image.ToArray());
        Assert.Contains("JSON", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ScanAsync_FalschesFormat_LiefertUnsupportedImageOhneAufruf()
    {
        var result = await UseCase.ScanAsync(Guid.NewGuid(), TestImages.Gif(), Ct);

        Assert.Equal(ScanFailure.UnsupportedImage, result.Failure);
        Assert.Empty(_client.ChatCalls);
    }

    [Fact]
    public async Task ScanAsync_LeeresBild_LiefertUnsupportedImage()
    {
        var result = await UseCase.ScanAsync(Guid.NewGuid(), ReadOnlyMemory<byte>.Empty, Ct);

        Assert.Equal(ScanFailure.UnsupportedImage, result.Failure);
    }

    [Fact]
    public async Task ScanAsync_ZuGrossesBild_LiefertImageTooLarge()
    {
        var result = await UseCase.ScanAsync(Guid.NewGuid(), TestImages.TooLarge(), Ct);

        Assert.Equal(ScanFailure.ImageTooLarge, result.Failure);
        Assert.Empty(_client.ChatCalls);
    }

    [Fact]
    public async Task ScanAsync_KeinAnbieter_LiefertAiNotConfiguredUndZaehltNicht()
    {
        _resolver.Provider = null;
        var user = Guid.NewGuid();

        var result = await UseCase.ScanAsync(user, TestImages.Png(), Ct);

        Assert.Equal(ScanFailure.AiNotConfigured, result.Failure);
        Assert.Empty(_client.ChatCalls);
        Assert.All(Enumerable.Range(0, ScanThrottle.MaxScans), _ => Assert.Null(_throttle.TryEnter(user)));
    }

    [Theory]
    [InlineData(AiCheckResult.Blocked, ScanFailure.OutboundBlocked)]
    [InlineData(AiCheckResult.Unauthorized, ScanFailure.AiUnauthorized)]
    [InlineData(AiCheckResult.Unreachable, ScanFailure.AiUnreachable)]
    public async Task ScanAsync_AnbieterFehler_LiefertPassendenFehler(AiCheckResult status, ScanFailure expected)
    {
        _client.ChatResult = AiChatResult.Failed(status);

        var result = await UseCase.ScanAsync(Guid.NewGuid(), TestImages.Png(), Ct);

        Assert.Equal(expected, result.Failure);
        Assert.Null(result.Response);
    }

    [Fact]
    public async Task ScanAsync_GrenzeErreicht_LiefertLimitReachedMitWartezeitOhneAufruf()
    {
        var user = Guid.NewGuid();
        for (var i = 0; i < ScanThrottle.MaxScans; i++)
        {
            await UseCase.ScanAsync(user, TestImages.Png(), Ct);
        }

        var result = await UseCase.ScanAsync(user, TestImages.Png(), Ct);

        Assert.Equal(ScanFailure.LimitReached, result.Failure);
        Assert.Equal(ScanThrottle.Window, result.RetryAfter);
        Assert.Equal(ScanThrottle.MaxScans, _client.ChatCalls.Count);
    }

    private sealed class FakeProviderResolver : IAiProviderResolver
    {
        public AiProvider? Provider { get; set; } = new(new Uri("https://ki.example/v1"), "modell", "sk-test-schluessel");

        public Task<AiProvider?> ResolveAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult(Provider);
    }
}
