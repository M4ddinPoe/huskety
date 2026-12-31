using Huskety.Contracts.Export;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Import;

/// <summary>
/// Was ein Import anlegt. Vergebene Ids werden uebersprungen, egal welchem Konto sie gehoeren und ob sie im Papierkorb liegen.
/// Der Eingang der Datei wird zum Eingang des Kontos (Aufgaben ohne Liste). Ein Verweis zaehlt nur, wenn das Ziel jetzt angelegt
/// wird oder im Konto ausserhalb des Papierkorbs existiert; sonst steht die Aufgabe im Eingang bzw. die Liste ohne Ordner.
/// </summary>
internal sealed record ImportPlan(
    IReadOnlyList<StoredFolder> Folders,
    IReadOnlyList<StoredList> Lists,
    IReadOnlyList<StoredTask> Tasks,
    ImportResponse Counts)
{
    /// <summary>Der Eingang der Datei. Er wird nie als Liste angelegt.</summary>
    public static Guid InboxOf(HusketyExport file) => file.Lists.Single(list => list.IsInbox).Id;

    /// <summary>Listen der Datei ausser dem Eingang.</summary>
    public static IReadOnlyList<ExportList> ListsOf(HusketyExport file) => [.. file.Lists.Where(list => !list.IsInbox)];

    /// <summary>Baut den Plan fuer das Konto <paramref name="ownerId"/>, gestempelt mit <paramref name="stamp"/>.</summary>
    public static ImportPlan Build(HusketyExport file, ImportTargets targets, Guid ownerId, Stamp stamp)
    {
        var inboxId = InboxOf(file);
        var sourceLists = ListsOf(file);
        var newFolders = file.Folders.Where(folder => !targets.Taken.Contains(folder.Id)).ToList();
        var newLists = sourceLists.Where(list => !targets.Taken.Contains(list.Id)).ToList();
        var newTasks = file.Tasks.Where(task => !targets.Taken.Contains(task.Id)).ToList();
        var folderIds = targets.OwnFolders.Union(newFolders.Select(folder => folder.Id)).ToHashSet();
        var listIds = targets.OwnLists.Union(newLists.Select(list => list.Id)).ToHashSet();
        return new ImportPlan(
            [.. newFolders.Select(folder => ImportMapper.ToFolder(folder, ownerId, stamp))],
            [.. newLists.Select(list => ImportMapper.ToList(list, ownerId, Resolve(list.FolderId, folderIds), stamp))],
            [.. newTasks.Select(task => ImportMapper.ToTask(task, ownerId, task.ListId == inboxId ? null : Resolve(task.ListId, listIds), stamp))],
            new ImportResponse(
                new ImportCount(newFolders.Count, file.Folders.Count - newFolders.Count),
                new ImportCount(newLists.Count, sourceLists.Count - newLists.Count),
                new ImportCount(newTasks.Count, file.Tasks.Count - newTasks.Count)));
    }

    private static Guid? Resolve(Guid? id, HashSet<Guid> existing) => id is { } value && existing.Contains(value) ? value : null;
}
