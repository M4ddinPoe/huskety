namespace Huskety.Server.Application.Ai;

/// <summary>Prompt mit einem Bild fuer eine Chat Completion. Bewusst kein Record, damit das Bild nie in Logs landet.</summary>
public sealed class AiImagePrompt(string text, ReadOnlyMemory<byte> image, string mediaType)
{
    public string Text { get; } = text;

    public ReadOnlyMemory<byte> Image { get; } = image;

    /// <summary><c>image/jpeg</c> oder <c>image/png</c>.</summary>
    public string MediaType { get; } = mediaType;
}
