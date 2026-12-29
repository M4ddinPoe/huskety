namespace Huskety.App.Application.Ntfy;

/// <summary>Ergebnis samt der Anbindung, wie sie danach auf dem Server steht (<c>null</c>, wenn unbekannt oder keine).</summary>
public sealed record NtfyResult(NtfyStatus Status, NtfySettingsDto? Settings);
