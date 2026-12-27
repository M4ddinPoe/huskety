using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Account;

namespace Huskety.App.Tests.Account;

public sealed class FileAccountSettingsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "huskety-test-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private string FilePath => Path.Combine(_folder, "account.json");

    private FileAccountSettings Create() => new(new FixedPath(Path.Combine(_folder, "huskety.db")));

    [Fact]
    public void SaveAccount_NeueInstanz_LiestGespeicherteWerte()
    {
        Create().SaveAccount("https://huskety.example.org", "anna");

        var reloaded = Create();

        Assert.Equal("https://huskety.example.org", reloaded.ServerAddress);
        Assert.Equal("anna", reloaded.UserName);
        Assert.False(reloaded.SessionExpired);
    }

    [Fact]
    public void SaveAccount_Schreiben_HinterlaesstKeineTempDatei()
    {
        Create().SaveAccount("https://huskety.example.org", "anna");

        Assert.True(File.Exists(FilePath));
        Assert.False(File.Exists(FilePath + ".tmp"));
    }

    [Fact]
    public void Zugriff_NachDemLesen_NutztDenSpeicherStattDerDatei()
    {
        var settings = Create();
        settings.SaveAccount("https://huskety.example.org", "anna");
        File.Delete(FilePath);

        Assert.Equal("anna", settings.UserName);
    }

    [Fact]
    public void Zugriff_UnlesbareDatei_GiltAlsLokalerModus()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, "{ kaputt");

        var settings = Create();

        Assert.Null(settings.ServerAddress);
        Assert.Null(settings.UserName);
        Assert.False(settings.SessionExpired);
    }

    [Fact]
    public void SetSessionExpired_Setzen_BleibtErhaltenUndBehaeltKonto()
    {
        var settings = Create();
        settings.SaveAccount("https://huskety.example.org", "anna");

        settings.SetSessionExpired(true);

        var reloaded = Create();
        Assert.True(reloaded.SessionExpired);
        Assert.Equal("anna", reloaded.UserName);
    }

    [Fact]
    public void Clear_MitKonto_LoeschtDateiUndWerte()
    {
        var settings = Create();
        settings.SaveAccount("https://huskety.example.org", "anna");

        settings.Clear();

        Assert.False(File.Exists(FilePath));
        Assert.Null(settings.ServerAddress);
        Assert.Null(Create().UserName);
    }

    [Fact]
    public void Clear_OhneDatei_WirftNicht()
    {
        var settings = Create();

        settings.Clear();

        Assert.Null(settings.ServerAddress);
    }

    private sealed class FixedPath(string path) : IDatabasePathProvider
    {
        public string DatabasePath { get; } = path;
    }
}
