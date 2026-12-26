namespace Huskety.Server.Application.Abstractions;

/// <summary>Eine offene Transaktion des Abgleichs. Wird sie ohne <see cref="CommitAsync"/> freigegeben, ist nichts gespeichert.</summary>
public interface ISyncTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
}
