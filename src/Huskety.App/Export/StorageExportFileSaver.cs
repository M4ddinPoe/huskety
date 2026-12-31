using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Huskety.App.Application.Abstractions;
using Huskety.App.Resources;

namespace Huskety.App.Export;

/// <summary>
/// US-701b: Speichern-Dialog des Systems ueber Avalonia, am Desktop wie auf Android (dort Storage Access Framework, ohne
/// Berechtigung). Die Datei gehoert danach dem Nutzer; die App merkt sich weder Pfad noch Inhalt.
/// </summary>
internal sealed class StorageExportFileSaver : IExportFileSaver
{
    private const string _extension = "json";

    public async Task<bool> SaveAsync(string fileName, ReadOnlyMemory<byte> content, CancellationToken cancellationToken)
    {
        if (CurrentTopLevel() is not { } topLevel)
        {
            throw new IOException("No window is available for the save dialog.");
        }

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = Strings.ExportPickerTitle,
            SuggestedFileName = fileName,
            DefaultExtension = _extension,
            ShowOverwritePrompt = true,
            FileTypeChoices =
            [
                new FilePickerFileType(Strings.ExportFileType) { Patterns = ["*." + _extension], MimeTypes = ["application/json"] },
            ],
        });
        if (file is null)
        {
            return false;
        }

        using (file)
        {
            await using var stream = await file.OpenWriteAsync();
            if (stream.CanSeek)
            {
                // Eine ueberschriebene, laengere Datei darf keinen Rest des alten Inhalts behalten.
                stream.SetLength(0);
            }

            await stream.WriteAsync(content, cancellationToken);
            await stream.FlushAsync(cancellationToken);
        }

        return true;
    }

    private static TopLevel? CurrentTopLevel() => Avalonia.Application.Current?.ApplicationLifetime switch
    {
        IClassicDesktopStyleApplicationLifetime desktop => desktop.MainWindow,
        ISingleViewApplicationLifetime { MainView: { } view } => TopLevel.GetTopLevel(view),
        _ => null,
    };
}
