using Huskety.Domain.Todos;

namespace Huskety.App.Application.Abstractions;

public interface IStepRepository : ISyncRepository<TaskStep>
{
    /// <summary>Alle Schritte einer Aufgabe, auch geloeschte.</summary>
    Task<IReadOnlyList<TaskStep>> ListByTaskAsync(Guid taskId, CancellationToken cancellationToken);
}
