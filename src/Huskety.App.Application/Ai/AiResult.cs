namespace Huskety.App.Application.Ai;

/// <summary>Ergebnis samt dem Zugang, wie er danach auf dem Server steht (<c>null</c>, wenn unbekannt).</summary>
public sealed record AiResult(AiStatus Status, AiAccessDto? Access);
