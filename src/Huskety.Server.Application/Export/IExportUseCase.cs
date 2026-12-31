using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Export;

/// <summary>Export der Daten des eigenen Kontos im Format <c>huskety-export</c> (<c>docs/export/README.md</c>).</summary>
public interface IExportUseCase
{
    /// <summary>
    /// Ordner, Listen (samt Eingang) und Aufgaben des Kontos ausserhalb des Papierkorbs. Der Dateiname traegt das heutige
    /// Datum in der Zeitzone des Kontos. <see cref="TodoOutcome.NotFound"/>, wenn es das Konto nicht (mehr) gibt.
    /// </summary>
    Task<TodoResult<ExportFile>> ExportAsync(Guid userId, CancellationToken cancellationToken);
}
