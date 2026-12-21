using Huskety.Domain.Todos;

namespace Huskety.App.Application.Abstractions;

public interface INoteRepository : ISyncRepository<Note>
{
    /// <summary>Die Notiz einer Aufgabe; bevorzugt eine nicht geloeschte. Null, wenn es keine gibt.</summary>
    Task<Note?> FindByTaskAsync(Guid taskId, CancellationToken cancellationToken);

    /// <summary>Kennungen aller Aufgaben mit einer nicht geloeschten Notiz.</summary>
    Task<IReadOnlySet<Guid>> ListTaskIdsWithNoteAsync(CancellationToken cancellationToken);
}
