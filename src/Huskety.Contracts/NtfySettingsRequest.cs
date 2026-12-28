namespace Huskety.Contracts;

/// <summary>ntfy-Anbindung per PUT /api/v1/account/ntfy.</summary>
/// <param name="ServerUrl">Adresse des ntfy-Servers (http oder https). Ohne Angabe gilt die Standardadresse des Huskety-Servers.</param>
/// <param name="Topic">Thema, 1 bis 64 Zeichen aus Buchstaben, Ziffern, <c>-</c> und <c>_</c>.</param>
/// <param name="Token">
/// Zugriffstoken fuer ntfy, nur schreibbar. Ohne Angabe (oder <c>null</c>) bleibt ein gespeichertes Token erhalten,
/// eine leere Zeichenkette entfernt es.
/// </param>
/// <param name="HideTitle">Erinnerungen ohne Aufgabentitel senden; ohne Angabe <c>false</c>.</param>
public sealed record NtfySettingsRequest(string? ServerUrl, string? Topic, string? Token = null, bool? HideTitle = null);
