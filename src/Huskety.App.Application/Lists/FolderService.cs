using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Application.Lists;

internal sealed class FolderService(IFolderRepository folders, ITodoListRepository lists, TimeProvider time) : IFolderService
{
    private const long _sortStep = 1000;

    public async Task<IReadOnlyList<FolderDto>> GetFoldersAsync(CancellationToken cancellationToken) =>
        (await VisibleAsync(cancellationToken)).Select(ToDto).ToList();

    public async Task<FolderDto> CreateAsync(string name, CancellationToken cancellationToken)
    {
        var visible = await VisibleAsync(cancellationToken);
        var sortOrder = visible.Count == 0 ? 0 : visible[^1].SortOrder.Value + _sortStep;
        var folder = Folder.Create(RequireName(name), sortOrder, time);
        await folders.SaveAsync(folder, cancellationToken);
        return ToDto(folder);
    }

    public async Task RenameAsync(Guid id, string name, CancellationToken cancellationToken)
    {
        var title = RequireName(name);
        var folder = await RequireAsync(id, cancellationToken);
        if (title != folder.Title.Value)
        {
            await folders.SaveAsync(folder.Rename(title, time.GetUtcNow()), cancellationToken);
        }
    }

    public async Task SetCollapsedAsync(Guid id, bool collapsed, CancellationToken cancellationToken)
    {
        var folder = await RequireAsync(id, cancellationToken);
        if (collapsed != folder.Collapsed.Value)
        {
            await folders.SaveAsync(folder.SetCollapsed(collapsed, time.GetUtcNow()), cancellationToken);
        }
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var folder = await RequireAsync(id, cancellationToken);
        var now = time.GetUtcNow();
        var all = await lists.ListAsync(cancellationToken);
        var next = NextSortOrder(all, null);
        var freed = all
            .Where(list => list.FolderId.Value == id)
            .OrderBy(list => list.SortOrder.Value)
            .ThenBy(list => list.Id)
            .Select((list, index) => list.MoveToFolder(null, now).MoveTo(next + (index * _sortStep), now))
            .ToList();
        await folders.SaveWithListsAsync(folder.MarkDeleted(now), freed, cancellationToken);
    }

    public async Task MoveListAsync(Guid listId, Guid? folderId, CancellationToken cancellationToken)
    {
        if (folderId is { } target)
        {
            await RequireAsync(target, cancellationToken);
        }

        var list = await lists.FindAsync(listId, cancellationToken);
        if (list is not { Deleted.Value: false })
        {
            throw new KeyNotFoundException("Liste nicht gefunden.");
        }

        if (list.IsInbox)
        {
            throw new InvalidOperationException("Der Eingang laesst sich nicht in einen Ordner legen.");
        }

        if (list.FolderId.Value != folderId)
        {
            var now = time.GetUtcNow();
            var next = NextSortOrder(await lists.ListAsync(cancellationToken), folderId);
            await lists.SaveAsync(list.MoveToFolder(folderId, now).MoveTo(next, now), cancellationToken);
        }
    }

    private static long NextSortOrder(IEnumerable<TodoList> all, Guid? folderId)
    {
        var sorts = all.Where(list => !list.Deleted.Value && !list.IsInbox && list.FolderId.Value == folderId).Select(list => list.SortOrder.Value).ToList();
        return sorts.Count == 0 ? 0 : sorts.Max() + _sortStep;
    }

    private static FolderDto ToDto(Folder folder) => new(folder.Id, folder.Title.Value, folder.Collapsed.Value);

    private static string RequireName(string name)
    {
        var trimmed = name?.Trim();
        return string.IsNullOrEmpty(trimmed) ? throw new ArgumentException("Der Name darf nicht leer sein.", nameof(name)) : trimmed;
    }

    private async Task<List<Folder>> VisibleAsync(CancellationToken cancellationToken) =>
        (await folders.ListAsync(cancellationToken))
            .Where(folder => !folder.Deleted.Value)
            .OrderBy(folder => folder.SortOrder.Value)
            .ThenBy(folder => folder.Id)
            .ToList();

    private async Task<Folder> RequireAsync(Guid id, CancellationToken cancellationToken)
    {
        var folder = await folders.FindAsync(id, cancellationToken);
        return folder is { Deleted.Value: false } ? folder : throw new KeyNotFoundException("Ordner nicht gefunden.");
    }
}
