using Huskety.Contracts.Export;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Import;

/// <summary>Import einer Exportdatei (<c>docs/export/README.md</c>) in das eigene Konto. Vorhandenes wird nie ueberschrieben.</summary>
public interface IImportUseCase
{
    /// <summary>
    /// Legt alle Eintraege der Datei an, deren Id noch frei ist, in einer Transaktion: ganz oder gar nicht.
    /// <see cref="TodoOutcome.Invalid"/>, wenn die Datei kein gueltiger Export ist (dann ist nichts gespeichert),
    /// <see cref="TodoOutcome.NotFound"/>, wenn es das Konto nicht (mehr) gibt.
    /// </summary>
    Task<TodoResult<ImportResponse>> ImportAsync(Actor actor, HusketyExport file, CancellationToken cancellationToken);
}
