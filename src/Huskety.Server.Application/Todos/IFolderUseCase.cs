using System.Text.Json;
using Huskety.Contracts;

namespace Huskety.Server.Application.Todos;

/// <summary>Ordner lesen, anlegen, aendern, loeschen (Papierkorb) und wiederherstellen. Gilt immer nur fuer das Konto des Aufrufers.</summary>
public interface IFolderUseCase
{
    Task<TodoResult<Page<FolderResponse>>> ListAsync(Actor actor, string? cursor, int? limit, CancellationToken cancellationToken);

    Task<TodoResult<FolderResponse>> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    Task<TodoResult<FolderResponse>> CreateAsync(Actor actor, CreateFolderRequest request, CancellationToken cancellationToken);

    /// <summary>JSON Merge Patch: nur gesendete Felder aendern sich.</summary>
    Task<TodoResult<FolderResponse>> PatchAsync(Actor actor, Guid id, JsonElement patch, CancellationToken cancellationToken);

    /// <summary>Legt den Ordner in den Papierkorb. Seine Listen bleiben erhalten und kommen auf die oberste Ebene.</summary>
    Task<TodoOutcome> DeleteAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    Task<TodoResult<FolderResponse>> RestoreAsync(Actor actor, Guid id, CancellationToken cancellationToken);
}
