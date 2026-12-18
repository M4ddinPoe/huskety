namespace Huskety.Poc.Handwriting;

/// <summary>Ein Foto im Fotoordner, das als data-URL verschickt werden kann.</summary>
internal sealed record Photo(string Path, string MimeType)
{
    /// <summary>Obergrenze von Mistral fuer ein einzelnes Bild.</summary>
    public const long MaxBytes = 10L * 1024 * 1024;

    private static readonly Dictionary<string, string> MimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".gif"] = "image/gif",
    };

    public string Name => System.IO.Path.GetFileName(Path);

    public static IReadOnlyList<Photo> FindAll(string directory) =>
        Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory)
                .Order(StringComparer.OrdinalIgnoreCase)
                .Select(TryCreate)
                .OfType<Photo>()
                .ToList()
            : [];

    public bool IsTooLarge() => new FileInfo(Path).Length > MaxBytes;

    public async Task<string> ToDataUrlAsync(CancellationToken cancellationToken)
    {
        var bytes = await File.ReadAllBytesAsync(Path, cancellationToken);
        return $"data:{MimeType};base64,{Convert.ToBase64String(bytes)}";
    }

    private static Photo? TryCreate(string path) =>
        MimeTypes.TryGetValue(System.IO.Path.GetExtension(path), out var mimeType) ? new Photo(path, mimeType) : null;
}
