using Huskety.Contracts;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Ai;

namespace Huskety.Server.Application.Scan;

/// <summary>
/// Reihenfolge: Bild pruefen, Anbieter bestimmen, erst dann einen Scan zaehlen. Ein ungueltiges Bild oder ein fehlender
/// Anbieter verbraucht also keinen der Scans der Stunde, jeder Aufruf beim Anbieter dagegen schon.
/// </summary>
internal sealed class ScanUseCase(IAiProviderResolver resolver, IAiClient client, IScanThrottle throttle) : IScanUseCase
{
    public async Task<ScanResult> ScanAsync(Guid userId, ReadOnlyMemory<byte> image, CancellationToken cancellationToken)
    {
        if (image.Length > ScanImage.MaxBytes)
        {
            return ScanResult.Failed(ScanFailure.ImageTooLarge);
        }

        if (ScanImage.MediaTypeOf(image.Span) is not { } mediaType)
        {
            return ScanResult.Failed(ScanFailure.UnsupportedImage);
        }

        if (await resolver.ResolveAsync(userId, cancellationToken) is not { } provider)
        {
            return ScanResult.Failed(ScanFailure.AiNotConfigured);
        }

        if (throttle.TryEnter(userId) is { } retryAfter)
        {
            return ScanResult.Failed(ScanFailure.LimitReached, retryAfter);
        }

        var answer = await client.CompleteWithImageAsync(new AiImagePrompt(ScanPrompt.Text, image, mediaType), provider, cancellationToken);
        return answer.Status == AiCheckResult.Succeeded
            ? ScanResult.Of(new ScanResponse(ScanAnswerParser.Parse(answer.Content)))
            : ScanResult.Failed(FailureOf(answer.Status));
    }

    private static ScanFailure FailureOf(AiCheckResult status) => status switch
    {
        AiCheckResult.Blocked => ScanFailure.OutboundBlocked,
        AiCheckResult.Unauthorized or AiCheckResult.KeyUnreadable => ScanFailure.AiUnauthorized,
        _ => ScanFailure.AiUnreachable,
    };
}
