using Huskety.Contracts;

namespace Huskety.App.Application.Abstractions;

/// <summary>Die Endpunkte fuer aufgehobene Notizfassungen. Fehler kommen als <see cref="ApiResult{T}"/>, nie als Ausnahme.</summary>
public interface INoteVersionApi
{
    Task<ApiResult<IReadOnlyList<NoteVersionResponse>>> ListNoteVersionsAsync(
        Uri server, string token, Guid taskId, CancellationToken cancellationToken);

    Task<ApiResult<bool>> RestoreNoteVersionAsync(
        Uri server, string token, Guid taskId, Guid versionId, CancellationToken cancellationToken);
}
