using Huskety.Contracts.Export;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Import;

internal sealed class ImportUseCase(
    IFolderStore folders,
    IListStore lists,
    ITaskStore tasks,
    ISyncStore sync,
    IUserRepository users,
    TimeProvider time) : IImportUseCase
{
    public async Task<TodoResult<ImportResponse>> ImportAsync(Actor actor, HusketyExport file, CancellationToken cancellationToken)
    {
        var errors = ImportValidator.Validate(file);
        if (errors.Any)
        {
            return errors.ToResult<ImportResponse>();
        }

        // Wie beim Abgleich: zuerst das Konto sperren, dann die Id-Vergabe (TakenIdsAsync). Ohne Commit ist nichts gespeichert.
        await using var transaction = await sync.BeginAsync(actor.UserId, cancellationToken);
        if (await users.FindByIdAsync(actor.UserId, cancellationToken) is null)
        {
            return TodoResults.NotFound<ImportResponse>();
        }

        var targets = await TargetsAsync(actor.UserId, file, cancellationToken);
        var plan = ImportPlan.Build(file, targets, actor.UserId, new Stamp(time.StorageNow(), actor.Device));
        Stage(plan);
        // Alle Stores teilen sich die Arbeitseinheit: ein Speichern legt alles an und vergibt die Aenderungsnummern fuer den Abgleich.
        await tasks.SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return TodoResults.Ok(plan.Counts);
    }

    private async Task<ImportTargets> TargetsAsync(Guid ownerId, HusketyExport file, CancellationToken cancellationToken)
    {
        var sourceLists = ImportPlan.ListsOf(file);
        var inboxId = ImportPlan.InboxOf(file);
        var ids = file.Folders.Select(folder => folder.Id)
            .Concat(sourceLists.Select(list => list.Id))
            .Concat(file.Tasks.Select(task => task.Id))
            .ToList();
        var taken = await tasks.TakenIdsAsync(ids, cancellationToken);
        var folderRefs = sourceLists.Select(list => list.FolderId).OfType<Guid>().Distinct().ToList();
        var listRefs = file.Tasks.Select(task => task.ListId).Where(id => id != inboxId).Distinct().ToList();
        var ownFolders = folderRefs.Count == 0 ? [] : await folders.FindManyAsync(ownerId, folderRefs, cancellationToken);
        var ownLists = listRefs.Count == 0 ? [] : await lists.FindManyAsync(ownerId, listRefs, cancellationToken);
        return new ImportTargets(
            taken,
            ownFolders.Where(folder => !folder.Deleted.Value).Select(folder => folder.Id).ToHashSet(),
            ownLists.Where(list => !list.Deleted.Value).Select(list => list.Id).ToHashSet());
    }

    private void Stage(ImportPlan plan)
    {
        foreach (var folder in plan.Folders)
        {
            folders.Stage(folder);
        }

        foreach (var list in plan.Lists)
        {
            lists.Stage(list);
        }

        foreach (var task in plan.Tasks)
        {
            tasks.Stage(task);
        }
    }
}
