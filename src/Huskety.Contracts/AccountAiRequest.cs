namespace Huskety.Contracts;

/// <summary>Eigener KI-Zugang per PUT /api/v1/account/ai (OpenAI-kompatibel).</summary>
/// <param name="BaseUrl">Basis-URL der API (http oder https), z. B. <c>https://api.mistral.ai/v1</c>.</param>
/// <param name="Model">Modell, das Bilder verarbeiten kann, z. B. <c>mistral-small-latest</c>.</param>
/// <param name="ApiKey">
/// Schluessel, nur schreibbar. Ohne Angabe (oder <c>null</c>) bleibt ein gespeicherter Schluessel erhalten,
/// eine leere Zeichenkette entfernt ihn.
/// </param>
public sealed record AccountAiRequest(string? BaseUrl, string? Model, string? ApiKey = null);
