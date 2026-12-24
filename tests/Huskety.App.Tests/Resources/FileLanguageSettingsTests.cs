using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Tests.Resources;

public sealed class FileLanguageSettingsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "huskety-lang-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    [Fact]
    public void Language_NichtGespeichert_IstNull()
    {
        using var provider = Build();

        Assert.Null(provider.GetRequiredService<ILanguageSettings>().Language);
    }

    [Fact]
    public void Save_Sprache_WirdSpaeterWiederGelesen()
    {
        using var provider = Build();
        provider.GetRequiredService<ILanguageSettings>().Save("de");

        using var next = Build();

        Assert.Equal("de", next.GetRequiredService<ILanguageSettings>().Language);
    }

    [Fact]
    public void Save_Null_SetztAufSystemsprache()
    {
        using var provider = Build();
        var settings = provider.GetRequiredService<ILanguageSettings>();
        settings.Save("de");

        settings.Save(null);

        Assert.Null(settings.Language);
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
