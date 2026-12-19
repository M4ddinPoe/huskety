namespace Huskety.Poc.Handwriting.Tests;

/// <summary>Leerer Ordner im Temp-Verzeichnis fuer AppSettings-Dateien, wird beim Dispose geloescht.</summary>
internal sealed class TempSettingsDirectory : IDisposable
{
    public TempSettingsDirectory()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "huskety-poc-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public TempSettingsDirectory WithShared(string json) => With(SettingsLoader.SharedFile, json);

    public TempSettingsDirectory WithLocal(string json) => With(SettingsLoader.LocalFile, json);

    public void Dispose() => Directory.Delete(Path, recursive: true);

    private TempSettingsDirectory With(string fileName, string json)
    {
        File.WriteAllText(System.IO.Path.Combine(Path, fileName), json);
        return this;
    }
}
