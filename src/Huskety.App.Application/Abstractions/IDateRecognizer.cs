using Huskety.App.Application.Tasks;

namespace Huskety.App.Application.Abstractions;

/// <summary>Erkennt Datum und Uhrzeit im eingetippten Titel mit festen Regeln (Deutsch, Englisch und die Sprache der App, offline, ohne KI).</summary>
public interface IDateRecognizer
{
    /// <summary>Die Erkennung oder null, wenn der Text kein Datum enthaelt oder danach kein Titel uebrig bliebe.</summary>
    DateRecognition? Recognize(string text);
}
