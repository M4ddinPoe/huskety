namespace Huskety.App.Application;

/// <summary>
/// Gemeinsame Schreibsperre von Listen- und Aufgaben-Use-Cases, damit Listenloeschen
/// und Aufgaben-Schreibvorgaenge einander nicht mit veraltetem Stand ueberholen.
/// </summary>
internal sealed class WriteGate : IDisposable
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public async Task<T> RunAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken)
    {
        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            return await action();
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public void Dispose() => _semaphore.Dispose();
}
