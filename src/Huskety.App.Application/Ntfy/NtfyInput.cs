namespace Huskety.App.Application.Ntfy;

/// <summary>Eingaben im Bereich "Benachrichtigungen".</summary>
/// <param name="ServerUrl">Eigene Adresse; leer heisst Standardadresse des Huskety-Servers.</param>
/// <param name="Topic">Topic bei ntfy.</param>
/// <param name="Token">Neues Zugriffstoken; leer behaelt ein gespeichertes.</param>
/// <param name="HideTitle">Erinnerungen ohne Aufgabentitel senden.</param>
/// <param name="RemoveToken">Ein gespeichertes Token entfernen (geht <paramref name="Token"/> vor).</param>
public sealed record NtfyInput(string ServerUrl, string Topic, string Token, bool HideTitle, bool RemoveToken = false);
