using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Huskety.App.Application.Abstractions;
using Huskety.App.Resources;

namespace Huskety.App.Export;

/// <summary>
/// US-702b: Dateiauswahl des Systems ueber Avalonia, am Desktop wie auf Android (dort Storage Access Framework, ohne
/// Berechtigung). Die App merkt sich weder Pfad noch Inhalt.
/// </summary>
internal sealed class StorageImportFilePicker : IImportFilePicker
{
    public async Task<byte[]?> PickAsync(int maxBytes, CancellationToken cancellationToken)
    {
        if (CurrentTopLevel() is not { } topLevel)
        {
            throw new IOException("No window is available for the file picker.");
        }

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Strings.ImportPickerTitle,
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType(Strings.ExportFileType) { Patterns = ["*.json"], MimeTypes = ["application/json"] },
            ],
        });
        if (files.Count == 0)
        {
            return null;
        }

        using var file = files[0];
        await using var stream = await file.OpenReadAsync();
        return await ReadCappedAsync(stream, maxBytes + 1, cancellationToken);
    }

    /// <summary>Liest hoechstens <paramref name="limit"/> Bytes; eine groessere Datei wird nicht ganz geladen.</summary>
    private static async Task<byte[]> ReadCappedAsync(Stream stream, int limit, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while (buffer.Length < limit
            && (read = await stream.ReadAsync(chunk.AsMemory(0, (int)Math.Min(chunk.Length, limit - buffer.Length)), cancellationToken)) > 0)
        {
            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }

    private static TopLevel? CurrentTopLevel() => Avalonia.Application.Current?.ApplicationLifetime switch
    {
        IClassicDesktopStyleApplicationLifetime desktop => desktop.MainWindow,
        ISingleViewApplicationLifetime { MainView: { } view } => TopLevel.GetTopLevel(view),
        _ => null,
    };
}
