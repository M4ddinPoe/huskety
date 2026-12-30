namespace Huskety.Server.Api.Endpoints;

/// <summary>
/// Nur fuer die OpenAPI-Beschreibung: das Formular von POST /api/v1/scan. Gelesen wird es von <see cref="ScanImageReader"/>,
/// nie ueber die Formularbindung, damit das Bild nicht auf die Platte gepuffert wird.
/// </summary>
/// <param name="Image">JPEG oder PNG, hoechstens 5 MB.</param>
internal sealed record ScanForm(IFormFile Image);
