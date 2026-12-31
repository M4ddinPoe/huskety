using Huskety.Contracts.Export;
using Huskety.Domain.Todos;

namespace Huskety.App.Application.Import;

/// <summary>
/// Was ein lokaler Import anlegt, mit denselben Regeln wie der Import des Servers (US-702a): Vergebene Ids werden uebersprungen,
/// auch im Papierkorb. Der Eingang der Datei wird zum Eingang dieses Geraets. Ein Verweis zaehlt nur, wenn das Ziel jetzt angelegt
/// wird oder ausserhalb des Papierkorbs existiert; sonst steht die Aufgabe im Eingang bzw. die Liste ohne Ordner.
/// Die Eintraege tragen die aufgeloesten Verweise; <c>ListId</c> jeder Aufgabe zeigt auf eine vorhandene oder neue Liste.
/// </summary>
public sealed record LocalImportPlan(
    IReadOnlyList<ExportFolder> Folders,
    IReadOnlyList<ExportList> Lists,
    IReadOnlyList<ExportTask> Tasks,
    ImportResponse Counts)
{
    private static readonly Guid _localInbox = TodoList.InboxIdFor(LocalUser.Id);

    /// <summary>Baut den Plan fuer eine gepruefte Datei (<see cref="LocalImportValidator"/>).</summary>
    internal static LocalImportPlan Build(HusketyExport file, LocalImportTargets targets)
    {
        var fileInbox = file.Lists.Single(list => list.IsInbox).Id;
        var sourceLists = file.Lists.Where(list => !list.IsInbox).ToList();
        bool IsFree(Guid id) => id != _localInbox && !targets.Taken.Contains(id);
        var newFolders = file.Folders.Where(folder => IsFree(folder.Id)).ToList();
        var newLists = sourceLists.Where(list => IsFree(list.Id)).ToList();
        var newTasks = file.Tasks.Where(task => IsFree(task.Id)).ToList();
        var folderIds = targets.AliveFolders.Union(newFolders.Select(folder => folder.Id)).ToHashSet();
        var listIds = targets.AliveLists.Union(newLists.Select(list => list.Id)).ToHashSet();
        return new LocalImportPlan(
            newFolders,
            [.. newLists.Select(list => list with { FolderId = Resolve(list.FolderId, folderIds) })],
            [.. newTasks.Select(task => task with
            {
                ListId = task.ListId == fileInbox ? _localInbox : Resolve(task.ListId, listIds) ?? _localInbox,
            })],
            new ImportResponse(
                new ImportCount(newFolders.Count, file.Folders.Count - newFolders.Count),
                new ImportCount(newLists.Count, sourceLists.Count - newLists.Count),
                new ImportCount(newTasks.Count, file.Tasks.Count - newTasks.Count)));
    }

    /// <summary>Alle Ids und Verweise der Datei: nur fuer sie muss der Bestand gelesen werden.</summary>
    internal static IReadOnlyCollection<Guid> IdsOf(HusketyExport file) =>
        file.Folders.Select(folder => folder.Id)
            .Concat(file.Lists.Select(list => list.Id))
            .Concat(file.Lists.Select(list => list.FolderId).OfType<Guid>())
            .Concat(file.Tasks.Select(task => task.Id))
            .Concat(file.Tasks.Select(task => task.ListId))
            .ToHashSet();

    private static Guid? Resolve(Guid? id, HashSet<Guid> existing) => id is { } value && existing.Contains(value) ? value : null;
}
