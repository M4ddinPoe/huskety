namespace Huskety.Contracts;

/// <summary>Antwort der Statusadresse. Sie braucht keine Anmeldung und enthaelt keine Nutzerdaten.</summary>
/// <param name="Name">Name des Dienstes.</param>
/// <param name="Status">"ok", solange der Server laeuft.</param>
public sealed record StatusResponse(string Name, string Status);
