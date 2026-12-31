using Huskety.Contracts.Export;

namespace Huskety.App.Application.Import;

/// <summary>Ergebnis des Imports: bei <see cref="ImportStatus.Ok"/> die Zahlen aus der Antwort des Servers, sonst <c>null</c>.</summary>
public sealed record ImportOutcome(ImportStatus Status, ImportResponse? Counts);
