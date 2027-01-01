namespace Huskety.App.Application.Import;

/// <summary>
/// Was vor einem lokalen Import schon da ist, beschraenkt auf die Ids und Verweise der Datei: <see cref="Taken"/> sind die
/// vergebenen Ids (jede Art, auch Papierkorb und endgueltig entfernte Eintraege), <see cref="AliveFolders"/> und
/// <see cref="AliveLists"/> die Ordner und Listen ausserhalb des Papierkorbs.
/// </summary>
public sealed record LocalImportTargets(IReadOnlySet<Guid> Taken, IReadOnlySet<Guid> AliveFolders, IReadOnlySet<Guid> AliveLists);
