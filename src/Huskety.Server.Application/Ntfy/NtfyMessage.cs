namespace Huskety.Server.Application.Ntfy;

/// <summary>Eine Nachricht an ntfy. <paramref name="Token"/> ist entschluesselt und darf nie geloggt werden.</summary>
public sealed record NtfyMessage(Uri ServerUrl, string Topic, string? Token, string Title, string Body);
