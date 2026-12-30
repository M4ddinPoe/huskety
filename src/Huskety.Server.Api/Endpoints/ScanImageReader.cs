using Huskety.Server.Application.Scan;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace Huskety.Server.Api.Endpoints;

/// <summary>
/// Liest das Feld <c>image</c> aus <c>multipart/form-data</c> direkt vom Rumpf in den Speicher. Bewusst ohne
/// <c>Request.Form</c>/<c>IFormFile</c>: Deren Puffer schreibt groessere Dateien auf die Platte, das Bild darf dort nie landen.
/// Gelesen wird hoechstens ein Byte ueber <see cref="ScanImage.MaxBytes"/>, ein groesseres Bild wird nicht weiter gelesen.
/// </summary>
internal static class ScanImageReader
{
    public const string FieldName = "image";

    /// <summary>Platz fuer Grenzen und Kopfzeilen der Teile zusaetzlich zum Bild.</summary>
    private const int _multipartOverhead = 64 * 1024;

    private const int _maxBoundaryLength = 70;

    /// <summary>Das Bild, oder <c>null</c> mit dem Grund, wenn der Rumpf kein brauchbares Formular mit Bild ist.</summary>
    public static async Task<(byte[]? Image, ScanImageError Error)> ReadAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        if (BoundaryOf(request) is not { } boundary)
        {
            return (null, ScanImageError.NotMultipart);
        }

        LimitBody(request.HttpContext);
        try
        {
            return await FindImageAsync(new MultipartReader(boundary, request.Body), cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException)
        {
            // Auch BadHttpRequestException (Rumpf ueber der Grenze) ist eine IOException.
            return exception is BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge }
                ? (null, ScanImageError.TooLarge)
                : (null, ScanImageError.Malformed);
        }
    }

    private static string? BoundaryOf(HttpRequest request)
    {
        if (!MediaTypeHeaderValue.TryParse(request.ContentType, out var mediaType)
            || !mediaType.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var boundary = HeaderUtilities.RemoveQuotes(mediaType.Boundary).Value;
        return string.IsNullOrWhiteSpace(boundary) || boundary.Length > _maxBoundaryLength ? null : boundary;
    }

    private static void LimitBody(HttpContext context)
    {
        if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
        {
            limit.MaxRequestBodySize = ScanImage.MaxBytes + _multipartOverhead;
        }
    }

    private static async Task<(byte[]? Image, ScanImageError Error)> FindImageAsync(
        MultipartReader reader, CancellationToken cancellationToken)
    {
        while (await reader.ReadNextSectionAsync(cancellationToken) is { } section)
        {
            if (IsImageField(section))
            {
                return await ReadCappedAsync(section.Body, cancellationToken);
            }

            await section.Body.DrainAsync(cancellationToken);
        }

        return (null, ScanImageError.Missing);
    }

    private static bool IsImageField(MultipartSection section) =>
        ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var disposition)
        && disposition.DispositionType.Equals("form-data", StringComparison.OrdinalIgnoreCase)
        && string.Equals(HeaderUtilities.RemoveQuotes(disposition.Name).Value, FieldName, StringComparison.Ordinal);

    private static async Task<(byte[]? Image, ScanImageError Error)> ReadCappedAsync(Stream body, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await body.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > ScanImage.MaxBytes)
            {
                return (null, ScanImageError.TooLarge);
            }

            buffer.Write(chunk, 0, read);
        }

        return (buffer.ToArray(), ScanImageError.None);
    }
}
