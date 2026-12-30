using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Huskety.App.Application.Abstractions;
using Huskety.App.Resources;

namespace Huskety.App.Desktop.Scan;

/// <summary>
/// Desktop (US-603c): Bild ueber die Dateiauswahl des Systems. Die Datei gehoert dem Nutzer und wird nur gelesen, nie
/// kopiert oder geloescht; geleert wird nur die Kopie im Speicher.
/// </summary>
internal sealed class DesktopScanPhotoSource : IScanPhotoSource
{
    public bool CanTakePhoto => false;

    public Task<ScanPhoto?> TakePhotoAsync(CancellationToken cancellationToken) => Task.FromResult<ScanPhoto?>(null);

    public async Task<ScanPhoto?> PickImageAsync(CancellationToken cancellationToken)
    {
        if (MainWindow() is not { } window)
        {
            throw new ScanPhotoUnavailableException();
        }

        var files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Strings.ScanPickerTitle,
            AllowMultiple = false,
            FileTypeFilter = [FilePickerFileTypes.ImageAll],
        });
        return files.Count == 0 ? null : await ReadAsync(files[0], cancellationToken);
    }

    private static async Task<ScanPhoto> ReadAsync(IStorageFile file, CancellationToken cancellationToken)
    {
        using (file)
        {
            var properties = await file.GetBasicPropertiesAsync();
            if (properties.Size > ScanPhoto.MaxBytes)
            {
                throw new ScanImageException(ScanImageError.TooLarge);
            }

            await using var stream = await file.OpenReadAsync();
            return await ScanPhoto.ReadAsync(stream, release: null, cancellationToken);
        }
    }

    private static Window? MainWindow() =>
        Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop ? desktop.MainWindow : null;
}
