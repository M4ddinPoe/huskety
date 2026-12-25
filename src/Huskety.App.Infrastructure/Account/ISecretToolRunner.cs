namespace Huskety.App.Infrastructure.Account;

/// <summary>Fuehrt <c>secret-tool</c> aus. Austauschbar, damit die Auswertung der Exit-Codes testbar ist.</summary>
internal interface ISecretToolRunner
{
    Task<SecretToolResult> RunAsync(string[] arguments, string? input, CancellationToken cancellationToken);
}
