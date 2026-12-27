using Huskety.App.Application.Abstractions;

namespace Huskety.App.Infrastructure.Account;

/// <summary>Zeitlimit fuer Zugriffe auf den System-Speicher: ein gesperrter Schluesselbund soll die App nicht ewig warten lassen.</summary>
internal static class SecretStoreTimeout
{
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Fuehrt blockierende Arbeit auf einem Hintergrund-Thread aus und wartet hoechstens bis zum Zeitlimit oder Abbruch.
    /// Ein nicht unterbrechbarer nativer Aufruf laeuft im Hintergrund zu Ende, der Aufrufer ist aber frei.
    /// </summary>
    public static async Task<T> RunAsync<T>(Func<T> work, CancellationToken cancellationToken)
    {
        try
        {
            return await Task.Run(work, cancellationToken).WaitAsync(Limit, cancellationToken);
        }
        catch (TimeoutException exception)
        {
            throw new SecretStoreException("Der System-Speicher antwortet nicht (Zeitlimit).", exception);
        }
    }
}
