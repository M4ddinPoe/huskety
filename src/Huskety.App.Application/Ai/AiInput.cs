namespace Huskety.App.Application.Ai;

/// <summary>Eingaben im Bereich "KI".</summary>
/// <param name="BaseUrl">Basis-URL der OpenAI-kompatiblen API.</param>
/// <param name="Model">Modell, das Bilder verarbeiten kann.</param>
/// <param name="ApiKey">Neuer Schluessel; leer behaelt einen gespeicherten.</param>
public sealed record AiInput(string BaseUrl, string Model, string ApiKey)
{
    /// <summary>Nichts eingegeben: "Verbindung testen" prueft dann nur den geltenden Zugang, ohne zu speichern.</summary>
    public bool IsEmpty => BaseUrl.Trim().Length == 0 && Model.Trim().Length == 0 && ApiKey.Trim().Length == 0;
}
