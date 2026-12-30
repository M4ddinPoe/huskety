namespace Huskety.App.Application.Ai;

/// <summary>KI-Zugang des Kontos. Der Schluessel selbst kommt nie zurueck, nur ob einer gespeichert ist.</summary>
/// <param name="BaseUrl">Basis-URL des eigenen Zugangs, leer ohne eigenen Zugang.</param>
/// <param name="Model">Modell des eigenen Zugangs, leer ohne eigenen Zugang.</param>
/// <param name="HasOwn">Ein eigener Zugang ist gespeichert (auch wenn der Admin eigene Zugaenge abgeschaltet hat).</param>
/// <param name="HasKey">Fuer den eigenen Zugang ist ein Schluessel gespeichert.</param>
/// <param name="Source">Welcher Zugang gerade gilt.</param>
public sealed record AiAccessDto(string BaseUrl, string Model, bool HasOwn, bool HasKey, AiSource Source);
