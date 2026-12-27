namespace Huskety.Server.Api.Composition;

/// <summary>
/// Uebergibt den Einrichtungscode ueber eine Datei, die nur der Serverprozess lesen darf. Das Log bleibt frei
/// von Zugangsdaten (siehe docs/festlegungen.md, Abschnitt Logs).
/// </summary>
internal static class SetupCodeFile
{
    private const string _configurationKey = "HUSKETY_SETUP_CODE_FILE";

    public static string PathFor(IConfiguration configuration) =>
        configuration[_configurationKey] is { Length: > 0 } path
            ? path
            : Path.Combine(Path.GetTempPath(), "huskety-setup-code");

    public static void Write(string path, string code)
    {
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        using var stream = new FileStream(path, options);
        using var writer = new StreamWriter(stream);
        writer.Write(code);
    }

    /// <summary>Entfernt eine Datei aus einem frueheren Start. Fehlt sie, passiert nichts.</summary>
    public static void Delete(string path) => File.Delete(path);
}
