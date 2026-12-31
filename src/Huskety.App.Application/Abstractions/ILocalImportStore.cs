using Huskety.App.Application.Import;
using Huskety.Contracts.Export;

namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Speichert einen Import im lokalen Modus (US-702c) in SQLite. Liest den Bestand und schreibt den Plan in einer Transaktion
/// ueber die normalen Schreibwege, damit die Aenderungen fuer einen spaeteren Abgleich vorgemerkt sind (US-409).
/// </summary>
public interface ILocalImportStore
{
    /// <summary>
    /// Liest den Bestand, laesst <paramref name="plan"/> daraus entscheiden, was angelegt wird, und legt es an, jedes Feld mit
    /// <paramref name="now"/> gestempelt. Ganz oder gar nicht: Bei einem Fehler oder Abbruch ist nichts gespeichert.
    /// </summary>
    Task<ImportResponse> ImportAsync(
        Func<LocalImportTargets, LocalImportPlan> plan, DateTimeOffset now, CancellationToken cancellationToken);
}
