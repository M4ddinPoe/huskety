namespace Huskety.App.Application.Lists;

/// <summary>Use Cases zum Verwalten von Ordnern (eine Ebene). Alles wird zuerst lokal gespeichert.</summary>
public interface IFolderService
{
    /// <summary>Sichtbare Ordner in der Reihenfolge, in der sie angelegt wurden bzw. verschoben sind.</summary>
    Task<IReadOnlyList<FolderDto>> GetFoldersAsync(CancellationToken cancellationToken);

    /// <summary>Legt einen Ordner ans Ende an.</summary>
    Task<FolderDto> CreateAsync(string name, CancellationToken cancellationToken);

    Task RenameAsync(Guid id, string name, CancellationToken cancellationToken);

    /// <summary>Klappt den Ordner zu oder auf; der Zustand bleibt gespeichert.</summary>
    Task SetCollapsedAsync(Guid id, bool collapsed, CancellationToken cancellationToken);

    /// <summary>Loescht den Ordner (Soft Delete). Seine Listen bleiben erhalten und liegen danach auf der obersten Ebene.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Legt die Liste in den Ordner oder (mit <c>null</c>) auf die oberste Ebene. Die Sortierposition bleibt, die Reihenfolge ergibt sich je Gruppe.</summary>
    Task MoveListAsync(Guid listId, Guid? folderId, CancellationToken cancellationToken);
}
