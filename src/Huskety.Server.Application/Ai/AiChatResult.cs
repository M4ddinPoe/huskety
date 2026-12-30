namespace Huskety.Server.Application.Ai;

/// <summary>Ergebnis einer Chat Completion. Bewusst kein Record, damit der erkannte Text nie ueber ToString in Logs landet.</summary>
public sealed class AiChatResult
{
    private AiChatResult(AiCheckResult status, string? content)
    {
        Status = status;
        Content = content;
    }

    public AiCheckResult Status { get; }

    /// <summary>Text der Antwort, nur bei <see cref="AiCheckResult.Succeeded"/>; kann leer sein.</summary>
    public string? Content { get; }

    public static AiChatResult Answered(string content) => new(AiCheckResult.Succeeded, content);

    public static AiChatResult Failed(AiCheckResult status) => new(status, null);
}
