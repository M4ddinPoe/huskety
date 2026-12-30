using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Ai;

namespace Huskety.Server.Tests.Ai;

/// <summary>Merkt sich die Aufrufe und antwortet mit <see cref="Result"/>.</summary>
internal sealed class FakeAiClient : IAiClient
{
    public AiCheckResult Result { get; set; } = AiCheckResult.Succeeded;

    public List<(Uri BaseUrl, string? ApiKey)> Calls { get; } = [];

    public Task<AiCheckResult> ListModelsAsync(Uri baseUrl, string? apiKey, CancellationToken cancellationToken)
    {
        Calls.Add((baseUrl, apiKey));
        return Task.FromResult(Result);
    }
}
