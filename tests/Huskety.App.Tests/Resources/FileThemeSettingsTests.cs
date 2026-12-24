using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Tests.Resources;

public sealed class FileThemeSettingsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "huskety-theme-" + Guid.NewGuid().ToString("N"));

    private string ThemeFile => Path.Combine(_folder, "theme.txt");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    [Fact]
    public void Theme_NichtGespeichert_IstSystem()
    {
        using var provider = Build();

        Assert.Equal(ThemeMode.System, provider.GetRequiredService<IThemeSettings>().Theme);
    }

    [Theory]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    public void Save_Thema_WirdSpaeterWiederGelesen(ThemeMode mode)
    {
        using var provider = Build();
        provider.GetRequiredService<IThemeSettings>().Save(mode);

        using var next = Build();

        Assert.Equal(mode, next.GetRequiredService<IThemeSettings>().Theme);
    }

    [Theory]
    [InlineData("kaputt")]
    [InlineData("")]
    [InlineData("42")]
    [InlineData("-1")]
    public void Theme_DefekterDateiinhalt_IstSystem(string content)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(ThemeFile, content);
        using var provider = Build();

        Assert.Equal(ThemeMode.System, provider.GetRequiredService<IThemeSettings>().Theme);
    }

    [Fact]
    public void Save_System_LoeschtDatei()
    {
        using var provider = Build();
        var settings = provider.GetRequiredService<IThemeSettings>();
        settings.Save(ThemeMode.Dark);

        settings.Save(ThemeMode.System);

        Assert.False(File.Exists(ThemeFile));
        Assert.Equal(ThemeMode.System, settings.Theme);
    }

    [Fact]
    public void Save_SystemOhneDatei_WirftNicht()
    {
        using var provider = Build();

        var exception = Record.Exception(() => provider.GetRequiredService<IThemeSettings>().Save(ThemeMode.System));

        Assert.Null(exception);
    }

    private ServiceProvider Build() => new ServiceCollection()
        .AddSingleton<IDatabasePathProvider>(new FixedPath(Path.Combine(_folder, "huskety.db")))
        .AddAppInfrastructure()
        .BuildServiceProvider();

    private sealed class FixedPath(string path) : IDatabasePathProvider
    {
        public string DatabasePath { get; } = path;
    }
}
