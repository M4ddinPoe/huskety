using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Huskety.Poc.Handwriting;

/// <summary>
/// Schickt alle Fotos nacheinander an das Modell und speichert je Foto die erkannten Zeilen.
/// Auf der Konsole erscheinen nur Dateinamen und Zeilenzahlen, nie der erkannte Text.
/// </summary>
internal static class PocRunner
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static async Task<int> RunAsync(string workingDirectory, CancellationToken cancellationToken)
    {
        var settings = await TryLoadSettingsAsync(workingDirectory);
        if (settings is null)
        {
            return 2;
        }

        var photosDirectory = Path.Combine(workingDirectory, settings.PhotosDirectory);
        var photos = Photo.FindAll(photosDirectory);
        if (photos.Count == 0)
        {
            await Console.Error.WriteLineAsync($"Keine Fotos (jpg, png, webp, gif) in {photosDirectory} gefunden.");
            return 2;
        }

        var outputDirectory = Path.Combine(workingDirectory, settings.OutputDirectory);
        Directory.CreateDirectory(outputDirectory);
        try
        {
            var succeeded = await ProcessAllAsync(settings, photos, outputDirectory, cancellationToken);
            Console.WriteLine($"{succeeded} von {photos.Count} Fotos erkannt. Ergebnisse: {outputDirectory}");
            return succeeded == photos.Count ? 0 : 1;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await Console.Error.WriteLineAsync("Abgebrochen.");
            return 130;
        }
    }

    private static async Task<PocSettings?> TryLoadSettingsAsync(string workingDirectory)
    {
        try
        {
            return SettingsLoader.Load(workingDirectory);
        }
        catch (InvalidOperationException ex)
        {
            await Console.Error.WriteLineAsync(ex.Message);
            return null;
        }
    }

    private static async Task<int> ProcessAllAsync(
        PocSettings settings, IReadOnlyList<Photo> photos, string outputDirectory, CancellationToken cancellationToken)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        Console.WriteLine($"{photos.Count} Fotos, Modell {settings.Model}, Adresse {settings.Endpoint}");
        return await ProcessPhotosAsync(
            new RecognitionClient(http, settings), settings.Model, photos, outputDirectory, cancellationToken);
    }

    /// <summary>Verarbeitet alle Fotos; ein Fehler bei einem Foto haelt die uebrigen nicht auf.</summary>
    internal static async Task<int> ProcessPhotosAsync(
        RecognitionClient client, string model, IReadOnlyList<Photo> photos, string outputDirectory, CancellationToken cancellationToken)
    {
        var succeeded = 0;
        foreach (var photo in photos)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await ProcessAsync(client, model, photo, outputDirectory, cancellationToken))
            {
                succeeded++;
            }
        }

        return succeeded;
    }

    private static async Task<bool> ProcessAsync(
        RecognitionClient client, string model, Photo photo, string outputDirectory, CancellationToken cancellationToken)
    {
        try
        {
            if (photo.IsTooLarge())
            {
                Console.WriteLine($"  {photo.Name}: uebersprungen, groesser als {Photo.MaxBytes / 1024 / 1024} MB");
                return false;
            }

            var result = await RecognizeAsync(client, model, photo, cancellationToken);
            var target = Path.Combine(outputDirectory, photo.Name + ".json");
            await File.WriteAllTextAsync(target, JsonSerializer.Serialize(result, JsonOptions), cancellationToken);
            Console.WriteLine($"  {photo.Name}: {result.Lines.Count} Zeilen in {result.DurationMs} ms");
            return true;
        }
        catch (Exception ex) when (IsPerPhotoFailure(ex) && !cancellationToken.IsCancellationRequested)
        {
            Console.WriteLine($"  {photo.Name}: Fehler - {ex.Message}");
            return false;
        }
    }

    private static async Task<RecognitionResult> RecognizeAsync(
        RecognitionClient client, string model, Photo photo, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var content = await client.RecognizeAsync(photo, cancellationToken);
        return new RecognitionResult(photo.Name, model, stopwatch.ElapsedMilliseconds, RecognizedLinesParser.Parse(content));
    }

    /// <summary>Fehler, die nur ein Foto betreffen: der Lauf geht mit dem naechsten Foto weiter.</summary>
    private static bool IsPerPhotoFailure(Exception ex) =>
        ex is HttpRequestException or JsonException or InvalidDataException or TaskCanceledException
            or IOException or UnauthorizedAccessException;
}
