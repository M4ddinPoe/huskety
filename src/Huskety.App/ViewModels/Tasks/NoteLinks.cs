using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>Links in Notizen: erlaubt sind nur absolute http-, https- und mailto-Adressen, alles andere wird ignoriert.</summary>
public static class NoteLinks
{
    private static readonly string[] _allowedSchemes = [Uri.UriSchemeHttp, Uri.UriSchemeHttps, Uri.UriSchemeMailto];

    /// <summary>Befehl fuer die Markdown-Vorschau: oeffnet den angeklickten Link im Standardbrowser bzw. Mailprogramm.</summary>
    public static ICommand OpenCommand { get; } = new AsyncRelayCommand<object?>(target => OpenAsync(target, LinkLauncher.OpenAsync));

    public static Uri? TryParse(string? target) =>
        Uri.TryCreate(target?.Trim(), UriKind.Absolute, out var uri) && _allowedSchemes.Contains(uri.Scheme) ? uri : null;

    internal static async Task OpenAsync(object? target, Func<Uri, Task> launch)
    {
        if (TryParse(target?.ToString()) is { } uri)
        {
            await launch(uri);
        }
    }
}
