using System.Text.Json;
using Huskety.Contracts;

namespace Huskety.Server.Application.Todos;

/// <summary>Aufgaben lesen, anlegen, aendern, loeschen (Papierkorb) und wiederherstellen. Gilt immer nur fuer das Konto des Aufrufers.</summary>
public interface ITaskUseCase
{
    Task<TodoResult<Page<TaskResponse>>> ListAsync(Actor actor, TaskQuery query, CancellationToken cancellationToken);

    Task<TodoResult<TaskResponse>> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    Task<TodoResult<TaskResponse>> CreateAsync(Actor actor, CreateTaskRequest request, CancellationToken cancellationToken);

    /// <summary>JSON Merge Patch: nur gesendete Felder aendern sich.</summary>
    Task<TodoResult<TaskResponse>> PatchAsync(Actor actor, Guid id, JsonElement patch, CancellationToken cancellationToken);

    Task<TodoOutcome> DeleteAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>Stellt die Aufgabe wieder her. Fehlt ihre Liste, kommt sie in den Eingang.</summary>
    Task<TodoResult<TaskResponse>> RestoreAsync(Actor actor, Guid id, CancellationToken cancellationToken);
}
