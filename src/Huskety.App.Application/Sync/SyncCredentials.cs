namespace Huskety.App.Application.Sync;

/// <summary>Zugangsdaten fuer den Abgleich. <paramref name="Key"/> trennt den Abgleichszustand je Serveradresse und Konto.</summary>
internal sealed record SyncCredentials(Uri Server, string Token, string Key);
