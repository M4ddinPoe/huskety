namespace Huskety.Server.Application.Abstractions;

/// <summary>
/// Fuehrt Aenderungen an Konten in einer Transaktion aus. Gleichzeitige Aufrufe laufen nacheinander,
/// damit sich zwei Admins nicht gegenseitig den letzten Admin wegnehmen.
/// </summary>
public interface IAccountTransaction
{
    Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken);
}
