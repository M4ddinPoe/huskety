using Huskety.App.Application.Abstractions;

namespace Huskety.App.Application.Notes;

internal sealed class NoteService(ITaskRepository tasks, WriteGate gate, TimeProvider time) : INoteService
{
    public async Task<string> GetAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var task = await tasks.FindAsync(taskId, cancellationToken);
        return task is { Deleted.Value: false } ? task.Note.Value : string.Empty;
    }

    /// <summary>Pruefen der Aufgabe und Speichern laufen unter der gemeinsamen Sperre, damit keine Notiz zu einer parallel geloeschten Aufgabe entsteht.</summary>
    public Task<bool> SaveAsync(Guid taskId, string text, CancellationToken cancellationToken)
    {
        var value = text ?? string.Empty;
        if (value.Length > INoteService.MaxLength)
        {
            throw new ArgumentException("Die Notiz ist zu lang.", nameof(text));
        }

        return gate.RunAsync(async () =>
        {
            var task = await tasks.FindAsync(taskId, cancellationToken);
            if (task is null or { Deleted.Value: true })
            {
                throw new KeyNotFoundException("Aufgabe nicht gefunden.");
            }

            var stored = string.IsNullOrWhiteSpace(value) ? string.Empty : value;
            var changed = task.SetNote(stored, time.GetUtcNow());
            if (!ReferenceEquals(changed, task))
            {
                await tasks.SaveAsync(changed, cancellationToken);
            }

            return changed.HasNote;
        }, cancellationToken);
    }
}
