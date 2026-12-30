using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Ai;

namespace Huskety.Server.Tests.Ai;

/// <summary>Merkt sich die Aufrufe und antwortet mit <see cref="Result"/> bzw. <see cref="ChatResult"/>.</summary>
internal sealed class FakeAiClient : IAiClient
{
    public AiCheckResult Result { get; set; } = AiCheckResult.Succeeded;

    public AiChatResult ChatResult { get; set; } = AiChatResult.Answered("""{"items":[]}""");

    public List<(Uri BaseUrl, string? ApiKey)> Calls { get; } = [];

    public List<(AiImagePrompt Prompt, AiProvider Provider)> ChatCalls { get; } = [];

    public Task<AiCheckResult> ListModelsAsync(Uri baseUrl, string? apiKey, CancellationToken cancellationToken)
    {
        Calls.Add((baseUrl, apiKey));
        return Task.FromResult(Result);
    }

    public Task<AiChatResult> CompleteWithImageAsync(AiImagePrompt prompt, AiProvider provider, CancellationToken cancellationToken)
    {
        ChatCalls.Add((prompt, provider));
        return Task.FromResult(ChatResult);
    }
}
