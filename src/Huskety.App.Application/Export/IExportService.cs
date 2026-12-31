namespace Huskety.App.Application.Export;

/// <summary>
/// Export der eigenen Daten (US-701b): mit Konto vom Server, im lokalen Modus aus SQLite, beides im Format
/// <c>huskety-export</c> Version 1. Gespeichert wird hier nichts.
/// </summary>
public interface IExportService
{
    /// <summary>
    /// Laedt bzw. erzeugt den Export. Mit Konto und ohne Verbindung <see cref="ExportStatus.Offline"/>, nie ein lokaler Ersatz.
    /// Ein Abbruch ueber das Token endet mit <see cref="OperationCanceledException"/>.
    /// </summary>
    Task<ExportOutcome> PrepareAsync(CancellationToken cancellationToken);
}
