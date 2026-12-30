namespace Huskety.Contracts;

/// <summary>Eigener KI-Zugang des Kontos. Der Schluessel wird nie ausgeliefert, nur ob einer gespeichert ist.</summary>
/// <param name="BaseUrl">Basis-URL des eigenen Zugangs, leer ohne eigenen Zugang.</param>
/// <param name="Model">Modell des eigenen Zugangs, leer ohne eigenen Zugang.</param>
/// <param name="HasKey">Fuer den eigenen Zugang ist ein Schluessel gespeichert.</param>
/// <param name="Source">Nur lesbar: welcher Zugang gerade gilt, <c>own</c>, <c>admin</c> oder <c>none</c> (<see cref="AiSources"/>).</param>
public sealed record AccountAiResponse(string? BaseUrl, string? Model, bool HasKey, string Source);
