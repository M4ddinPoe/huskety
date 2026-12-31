namespace Huskety.Server.Application.Abstractions;

/// <summary>
/// Fuehrt mehrere Lesezugriffe auf denselben Datenstand aus: Aenderungen, die waehrenddessen gespeichert werden,
/// sieht keiner der Zugriffe. Die Stores eines Aufrufs teilen sich die Arbeitseinheit und lesen darin mit.
/// </summary>
public interface IReadSnapshot
{
    Task<T> RunAsync<T>(Func<Task<T>> read, CancellationToken cancellationToken);
}
