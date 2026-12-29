namespace Huskety.App.Application.Ntfy;

/// <summary>Gespeicherte ntfy-Anbindung des Kontos. Das Token selbst kommt nie zurueck, nur ob eines gespeichert ist.</summary>
/// <param name="ServerUrl">Eigene Adresse oder leer.</param>
/// <param name="EffectiveServerUrl">Die Adresse, die tatsaechlich gilt, oder <c>null</c>, wenn keine gilt.</param>
/// <param name="Topic">Topic bei ntfy.</param>
/// <param name="HasToken">Ein Zugriffstoken ist gespeichert.</param>
/// <param name="HideTitle">Erinnerungen werden ohne Aufgabentitel gesendet.</param>
/// <param name="LastError">Fehler des letzten Versands, <c>null</c> nach einem erfolgreichen.</param>
public sealed record NtfySettingsDto(
    string ServerUrl, string? EffectiveServerUrl, string Topic, bool HasToken, bool HideTitle, NtfyStatus? LastError);
