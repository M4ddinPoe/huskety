namespace Huskety.Server.Application.Import;

/// <summary>
/// Was vor einem Import schon da ist: <see cref="Taken"/> sind alle vergebenen Ids (jedes Konto, jede Art, auch Papierkorb und
/// Loeschspuren), <see cref="OwnFolders"/> und <see cref="OwnLists"/> die verwiesenen Ordner und Listen des Kontos ausserhalb des Papierkorbs.
/// </summary>
internal sealed record ImportTargets(IReadOnlySet<Guid> Taken, IReadOnlySet<Guid> OwnFolders, IReadOnlySet<Guid> OwnLists);
