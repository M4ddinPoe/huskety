namespace Huskety.App.Infrastructure.Account;

/// <summary>Ergebnis eines <c>secret-tool</c>-Aufrufs: Exit-Code, Standardausgabe und Fehlerausgabe.</summary>
internal sealed record SecretToolResult(int ExitCode, string Output, string Error);
