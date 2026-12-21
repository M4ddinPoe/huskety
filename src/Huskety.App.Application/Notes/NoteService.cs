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

            var all = await notes.ListByTaskAsync(taskId, cancellationToken);
            var changed = Apply(all, taskId, value);
            foreach (var note in changed)
            {
                await notes.SaveAsync(note, cancellationToken);
            }

            return !string.IsNullOrWhiteSpace(value);
        }, cancellationToken);
    }

    /// <summary>Die erste Notiz behaelt den Text; weitere aktive Notizen der Aufgabe werden geloescht, damit genau eine sichtbar bleibt (bei leerem Text alle).</summary>
    private List<Note> Apply(IReadOnlyList<Note> all, Guid taskId, string value)
    {
        var now = time.GetUtcNow();
        var empty = string.IsNullOrWhiteSpace(value);
        var changed = new List<Note>();
        foreach (var extra in all.Skip(empty ? 0 : 1).Where(note => !note.Deleted.Value))
        {
            changed.Add(extra.MarkDeleted(now));
        }

        if (!empty && ApplyText(all.Count > 0 ? all[0] : null, taskId, value, now) is { } primary)
        {
            changed.Add(primary);
        }

        return changed;
    }

    private Note? ApplyText(Note? existing, Guid taskId, string value, DateTimeOffset now)
    {

        if (existing is null)
        {
            return Note.Create(taskId, value, time);
        }

        var unchanged = !existing.Deleted.Value && existing.Text.Value == value;
        return unchanged ? null : existing.Edit(value, now);
    }
}
