namespace Huskety.Contracts;

/// <summary>ntfy-Anbindung des Kontos. Das Token wird nie ausgeliefert, nur ob eines gespeichert ist.</summary>
/// <param name="ServerUrl">Eigene Adresse des ntfy-Servers oder leer.</param>
/// <param name="EffectiveServerUrl">Adresse, die tatsaechlich gilt: die eigene, sonst die Standardadresse des Servers.</param>
/// <param name="Topic">Thema bei ntfy.</param>
/// <param name="HasToken">Ein Zugriffstoken ist gespeichert.</param>
/// <param name="HideTitle">Erinnerungen werden ohne Aufgabentitel gesendet.</param>
/// <param name="LastError">Nur lesbar: Problem-Type des letzten fehlgeschlagenen Versands, leer nach einem erfolgreichen.</param>
public sealed record NtfySettingsResponse(
    string? ServerUrl, string? EffectiveServerUrl, string Topic, bool HasToken, bool HideTitle, string? LastError);
