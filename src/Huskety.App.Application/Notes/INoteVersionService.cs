namespace Huskety.App.Application.Notes;

/// <summary>
/// Aufgehobene Fassungen der Notiz (US-407). Die Zahl liegt lokal und gilt auch offline; die Fassungen selbst
/// kommen nur vom Server und werden erst beim Oeffnen geladen.
/// </summary>
public interface INoteVersionService
{
    /// <summary>Die lokal bekannte Zahl der Fassungen.</summary>
    Task<int> CountAsync(Guid taskId, CancellationToken cancellationToken);

    /// <summary>Laedt die Fassungen vom Server, neueste zuerst.</summary>
    Task<NoteVersionList> ListAsync(Guid taskId, CancellationToken cancellationToken);

    /// <summary>
    /// Stellt eine Fassung auf dem Server wieder her und gleicht danach ab, damit die Notiz lokal ankommt.
    /// Die bis dahin aktuelle Notiz hebt der Server selbst als Fassung auf.
    /// </summary>
    Task<NoteVersionStatus> RestoreAsync(Guid taskId, Guid versionId, CancellationToken cancellationToken);
}
