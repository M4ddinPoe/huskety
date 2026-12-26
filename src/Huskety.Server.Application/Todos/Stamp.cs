namespace Huskety.Server.Application.Todos;

/// <summary>Zeitpunkt und Geraet, mit denen eine Aenderung gestempelt wird.</summary>
internal sealed record Stamp(DateTimeOffset Now, string Device);
