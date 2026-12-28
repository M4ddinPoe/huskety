using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Application.Lists;

internal sealed class ListService(ITodoListRepository lists, ITaskRepository tasks, WriteGate gate, TimeProvider time) : IListService
{
    private const long _sortStep = 1000;

    /// <summary>Der Eingang steht immer an erster Stelle; er wird beim ersten Aufruf angelegt.</summary>
    public async Task<IReadOnlyList<ListDto>> GetListsAsync(CancellationToken cancellationToken)
    {
        var inbox = await EnsureInboxAsync(cancellationToken);
        var visible = await VisibleAsync(cancellationToken);
        var counts = await tasks.CountActiveByListAsync(cancellationToken);
        return visible.Prepend(inbox).Select(list => ToDto(list, counts.GetValueOrDefault(list.Id))).ToList();
    }

    /// <summary>
    /// Legt den Eingang an, falls er fehlt, und reaktiviert ihn, falls er geloescht wurde.
    /// Die feste Kennung verhindert doppelte Eingaenge auf mehreren Geraeten.
    /// </summary>
    private async Task<TodoList> EnsureInboxAsync(CancellationToken cancellationToken)
    {
        var id = TodoList.InboxIdFor(LocalUser.Id);
        var found = await lists.FindAsync(id, cancellationToken);
        return found is { Deleted.Value: false } ? found : await gate.RunAsync(async () =>
        {
            var existing = await lists.FindAsync(id, cancellationToken);
            if (existing is { Deleted.Value: false })
            {
                return existing;
            }

            if (existing is null)
            {
                var created = TodoList.CreateInbox(LocalUser.Id, time);
                await lists.SaveAsync(created, cancellationToken);
                return created;
            }

            return await RestoreInboxAsync(existing, cancellationToken);
        }, cancellationToken);
    }

    /// <summary>
    /// Reaktiviert den Eingang samt der Aufgaben, die beim Loeschen des Eingangs mitgeloescht wurden
    /// (gleicher Loeschzeitpunkt). Einzeln vorher geloeschte Aufgaben bleiben geloescht.
    /// </summary>
    private async Task<TodoList> RestoreInboxAsync(TodoList deleted, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var cascaded = (await tasks.ListByListAsync(deleted.Id, cancellationToken))
            .Where(t => t.Deleted.Value && !t.IsPurged && t.Deleted.UpdatedAt == deleted.Deleted.UpdatedAt)
            .Select(t => t.Restore(now))
            .ToList();
        var inbox = deleted.Restore(now);
        await lists.SaveWithTasksAsync(inbox, cascaded, cancellationToken);
        return inbox;
    }

    public async Task<ListDto> CreateAsync(string name, CancellationToken cancellationToken)
    {
        var visible = await VisibleAsync(cancellationToken);
        var sortOrder = visible.Count == 0 ? 0 : visible[^1].SortOrder.Value + _sortStep;
        var list = TodoList.Create(RequireName(name), sortOrder, ListPalette.RandomColor(), TodoList.DefaultIcon, time);
        await lists.SaveAsync(list, cancellationToken);
        return ToDto(list, 0);
    }

    public Task UpdateAsync(Guid id, string name, string color, string icon, CancellationToken cancellationToken) =>
        gate.RunAsync(async () =>
        {
            await UpdateCoreAsync(id, name, color, icon, cancellationToken);
            return true;
        }, cancellationToken);

    private async Task UpdateCoreAsync(Guid id, string name, string color, string icon, CancellationToken cancellationToken)
    {
        var title = RequireName(name);
        var list = await RequireAsync(id, cancellationToken);
        var iconUnchanged = icon == list.Icon.Value;
        if (!ListPalette.IsValidColor(color) || !(iconUnchanged || ListPalette.IsValidIcon(icon)))
        {
            throw new ArgumentException("Farbe oder Symbol ungueltig.");
        }

        var now = time.GetUtcNow();
        var updated = list;
        updated = title == list.Title.Value ? updated : updated.Rename(title, now);
        updated = color == list.Color.Value ? updated : updated.Recolor(color, now);
        updated = icon == list.Icon.Value ? updated : updated.ChangeIcon(icon, now);
        if (updated != list)
        {
            await lists.SaveAsync(updated, cancellationToken);
        }
    }

    public async Task MoveAsync(Guid id, int newIndex, CancellationToken cancellationToken)
    {
        var visible = await VisibleAsync(cancellationToken);
        var moving = visible.Find(list => list.Id == id) ?? throw new KeyNotFoundException("Liste nicht gefunden.");
        var ordered = visible.Where(list => list.FolderId.Value == moving.FolderId.Value).ToList();
        ordered.Remove(moving);
        ordered.Insert(Math.Clamp(newIndex, 0, ordered.Count), moving);

        var now = time.GetUtcNow();
        var changed = new List<TodoList>();
        for (var index = 0; index < ordered.Count; index++)
        {
            var wanted = index * _sortStep;
            if (ordered[index].SortOrder.Value != wanted)
            {
                changed.Add(ordered[index].MoveTo(wanted, now));
            }
        }

        await lists.SaveAllAsync(changed, cancellationToken);
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken) =>
        gate.RunAsync(async () =>
        {
            var list = await RequireAsync(id, cancellationToken);
            var now = time.GetUtcNow();
            var deleted = (await tasks.ListActiveByListAsync(id, cancellationToken))
                .Select(t => t.MarkDeleted(now))
                .ToList();
            await lists.SaveWithTasksAsync(list.MarkDeleted(now), deleted, cancellationToken);
            return true;
        }, cancellationToken);

    private static ListDto ToDto(TodoList list, int taskCount) =>
        new(list.Id, list.Title.Value, ListPalette.DisplayColor(list.Color.Value), list.Icon.Value, taskCount, list.FolderId.Value, list.IsInbox);

    private static string RequireName(string name)
    {
        var trimmed = name?.Trim();
        return string.IsNullOrEmpty(trimmed) ? throw new ArgumentException("Der Name darf nicht leer sein.", nameof(name)) : trimmed;
    }

    private async Task<List<TodoList>> VisibleAsync(CancellationToken cancellationToken) =>
        (await lists.ListAsync(cancellationToken))
            .Where(list => !list.Deleted.Value && !list.IsInbox)
            .OrderBy(list => list.SortOrder.Value)
            .ThenBy(list => list.Id)
            .ToList();

    private async Task<TodoList> RequireAsync(Guid id, CancellationToken cancellationToken)
    {
        var list = await lists.FindAsync(id, cancellationToken);
        if (list is { IsInbox: true })
        {
            throw new InvalidOperationException("Der Eingang laesst sich nicht aendern oder loeschen.");
        }

        return list is { Deleted.Value: false } ? list : throw new KeyNotFoundException("Liste nicht gefunden.");
    }
}
