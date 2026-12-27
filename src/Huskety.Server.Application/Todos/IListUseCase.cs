using System.Text.Json;
using Huskety.Contracts;

namespace Huskety.Server.Application.Todos;

/// <summary>Listen lesen, anlegen, aendern, loeschen (Papierkorb) und wiederherstellen. Gilt immer nur fuer das Konto des Aufrufers.</summary>
public interface IListUseCase
{
    Task<TodoResult<Page<ListResponse>>> ListAsync(Actor actor, string? cursor, int? limit, CancellationToken cancellationToken);

    Task<TodoResult<ListResponse>> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    Task<TodoResult<ListResponse>> CreateAsync(Actor actor, CreateListRequest request, CancellationToken cancellationToken);

    /// <summary>JSON Merge Patch: nur gesendete Felder aendern sich.</summary>
    Task<TodoResult<ListResponse>> PatchAsync(Actor actor, Guid id, JsonElement patch, CancellationToken cancellationToken);

    /// <summary>Legt die Liste samt ihren Aufgaben in den Papierkorb.</summary>
    Task<TodoOutcome> DeleteAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>Stellt die Liste und die mit ihr geloeschten Aufgaben wieder her. Fehlt der Ordner, kommt sie auf die oberste Ebene.</summary>
    Task<TodoResult<ListResponse>> RestoreAsync(Actor actor, Guid id, CancellationToken cancellationToken);
}
