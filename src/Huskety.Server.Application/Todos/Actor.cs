namespace Huskety.Server.Application.Todos;

/// <summary>Wer ruft auf: das Konto und die Kennung der Sitzung (spaeter des Zugriffstokens), die als Geraet in den Zeitstempeln steht.</summary>
public sealed record Actor(Guid UserId, string Device);
