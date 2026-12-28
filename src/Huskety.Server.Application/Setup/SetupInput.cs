using System.Net;

namespace Huskety.Server.Application.Setup;

/// <summary>Eingaben der Ersteinrichtung.</summary>
/// <param name="Source">Quelladresse der Anfrage (nach den Forwarded Headers), null wenn unbekannt.</param>
public sealed record SetupInput(string Code, string UserName, string Password, IPAddress? Source);
