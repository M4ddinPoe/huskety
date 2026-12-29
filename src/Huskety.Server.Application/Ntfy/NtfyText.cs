namespace Huskety.Server.Application.Ntfy;

/// <summary>Titel und Text einer Nachricht, bereits in der Sprache des Nutzers.</summary>
public sealed record NtfyText(string Title, string Body);
