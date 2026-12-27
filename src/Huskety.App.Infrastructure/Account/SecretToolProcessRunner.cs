using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>
/// Startet <c>secret-tool</c> als Prozess. Der Prozess laeuft asynchron, damit ein Entsperr-Dialog des
/// Schluesselbunds die Oberflaeche nicht blockiert; ein Abbruch oder das Zeitlimit beendet den Prozess.
/// </summary>
internal sealed class SecretToolProcessRunner : ISecretToolRunner
{
    public async Task<SecretToolResult> RunAsync(string[] arguments, string? input, CancellationToken cancellationToken)
    {
        var info = new ProcessStartInfo("secret-tool")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardOutputEncoding = Encoding.UTF8,
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(SecretStoreTimeout.Limit);
        try
        {
            using var process = Process.Start(info) ?? throw new SecretStoreException("secret-tool startet nicht.");
            return await RunProcessAsync(process, input, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SecretStoreException("secret-tool antwortet nicht (Zeitlimit).");
        }
        catch (Exception exception) when (exception is Win32Exception or IOException)
        {
            throw new SecretStoreException("secret-tool ist nicht verfuegbar.", exception);
        }
    }

    private static async Task<SecretToolResult> RunProcessAsync(Process process, string? input, CancellationToken token)
    {
        try
        {
            var output = process.StandardOutput.ReadToEndAsync(token);
            var error = process.StandardError.ReadToEndAsync(token);
            await process.StandardInput.WriteAsync((input ?? string.Empty).AsMemory(), token);
            process.StandardInput.Close();
            await process.WaitForExitAsync(token);
            return new SecretToolResult(process.ExitCode, await output, await error);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }
}
