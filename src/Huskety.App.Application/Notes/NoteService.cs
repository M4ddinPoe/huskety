using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Application.Notes;

internal sealed class NoteService(INoteRepository notes, ITaskRepository tasks, WriteGate gate, TimeProvider time) : INoteService
{
    public async Task<string> GetAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var note = await notes.FindByTaskAsync(taskId, cancellationToken);
        return note is { Deleted.Value: false } ? note.Text.Value : string.Empty;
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

            var existing = await notes.FindByTaskAsync(taskId, cancellationToken);
            var changed = Apply(existing, taskId, value);
            if (changed is not null)
            {
                await notes.SaveAsync(changed, cancellationToken);
            }

            return !string.IsNullOrWhiteSpace(value);
        }, cancellationToken);
    }

    private Note? Apply(Note? existing, Guid taskId, string value)
    {
        var now = time.GetUtcNow();
        if (string.IsNullOrWhiteSpace(value))
        {
            return existing is { Deleted.Value: false } ? existing.MarkDeleted(now) : null;
        }

        if (existing is null)
        {
            return Note.Create(taskId, value, time);
        }

        var unchanged = !existing.Deleted.Value && existing.Text.Value == value;
        return unchanged ? null : existing.Edit(value, now);
    }
}
