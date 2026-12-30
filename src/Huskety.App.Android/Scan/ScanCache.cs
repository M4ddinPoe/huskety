using Android.Content;

namespace Huskety.App.Android.Scan;

/// <summary>
/// Ablage des Kamerafotos im Cache der App (<c>cache/scan</c>), freigegeben ueber den <c>FileProvider</c> aus dem Manifest.
/// Vor jeder Aufnahme wird geleert, was ein abgebrochener Lauf (etwa ein beendeter Prozess) dort liegen liess.
/// </summary>
internal static class ScanCache
{
    private const string _folder = "scan";

    /// <summary>Muss zu <c>android:authorities</c> des Providers im Manifest passen.</summary>
    public static string Authority(Context context) => context.PackageName + ".scanfiles";

    public static string NewPhotoPath(Context context)
    {
        var folder = Path.Combine(context.CacheDir?.AbsolutePath ?? throw new IOException("No cache directory."), _folder);
        if (Directory.Exists(folder))
        {
            foreach (var leftover in Directory.EnumerateFiles(folder))
            {
                Delete(leftover);
            }
        }

        Directory.CreateDirectory(folder);
        return Path.Combine(folder, Guid.NewGuid().ToString("N") + ".jpg");
    }

    /// <summary>Entfernt die Datei; scheitert das, raeumt die naechste Aufnahme sie weg.</summary>
    public static void Delete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Bleibt bis zur naechsten Aufnahme liegen; danach wird der Ordner geleert.
        }
    }
}
