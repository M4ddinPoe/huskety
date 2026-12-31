using Huskety.Contracts.Export;

namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Erzeugt den Export im lokalen Modus selbst aus SQLite (US-701b), im selben Format wie der Server
/// (<c>docs/export/README.md</c>): ohne Papierkorb, Verweise nur auf Eintraege desselben Exports.
/// </summary>
public interface ILocalExportSource
{
    Task<HusketyExport> ReadAsync(DateTimeOffset exportedAt, CancellationToken cancellationToken);
}
