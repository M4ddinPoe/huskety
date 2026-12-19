namespace Huskety.Poc.Handwriting.Tests;

public sealed class SettingsLoaderTests
{
    private const string Shared = """
        {
          "Recognition": {
            "Endpoint": "https://api.example.test/v1",
            "Model": "shared-model",
            "ApiKey": "",
            "Prompt": "Lies den Zettel."
          }
        }
        """;

    [Fact]
    public void Load_LocalFileOverridesShared_UsesLocalValues()
    {
        // Arrange
        using var directory = new TempSettingsDirectory()
            .WithShared(Shared)
            .WithLocal("""{"Recognition": {"ApiKey": "test-key", "Model": "local-model"}}""");

        // Act
        var settings = SettingsLoader.Load(directory.Path);

        // Assert
        Assert.Equal("test-key", settings.ApiKey);
        Assert.Equal("local-model", settings.Model);
        Assert.Equal("Lies den Zettel.", settings.Prompt);
    }

    [Fact]
    public void Load_OptionalValuesMissing_UsesDefaults()
    {
        // Arrange
        using var directory = new TempSettingsDirectory()
            .WithShared(Shared)
            .WithLocal("""{"Recognition": {"ApiKey": "test-key"}}""");

        // Act
        var settings = SettingsLoader.Load(directory.Path);

        // Assert
        Assert.True(settings.JsonMode);
        Assert.Equal("photos", settings.PhotosDirectory);
        Assert.Equal("output", settings.OutputDirectory);
    }

    [Fact]
    public void Load_EndpointWithoutTrailingSlash_KeepsVersionPathForRequests()
    {
        // Arrange
        using var directory = new TempSettingsDirectory()
            .WithShared(Shared)
            .WithLocal("""{"Recognition": {"ApiKey": "test-key"}}""");

        // Act
        var settings = SettingsLoader.Load(directory.Path);

        // Assert
        Assert.Equal("https://api.example.test/v1/chat/completions", new Uri(settings.Endpoint, "chat/completions").ToString());
    }

    [Fact]
    public void Load_NoLocalFile_ThrowsBecauseApiKeyIsMissing()
    {
        // Arrange
        using var directory = new TempSettingsDirectory().WithShared(Shared);

        // Act
        var error = Assert.Throws<InvalidOperationException>(() => SettingsLoader.Load(directory.Path));

        // Assert
        Assert.Contains("ApiKey", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"Recognition": {"ApiKey": "test-key", "Endpoint": "ftp://example.test"}}""", "Endpoint")]
    [InlineData("""{"Recognition": {"ApiKey": "test-key", "Endpoint": "keine adresse"}}""", "Endpoint")]
    [InlineData("""{"Recognition": {"ApiKey": "test-key", "Model": ""}}""", "Model")]
    [InlineData("""{"Recognition": {"ApiKey": "test-key", "Prompt": 5}}""", "Prompt")]
    [InlineData("""{"Recognition": {"ApiKey": "test-key", "JsonMode": "ja"}}""", "JsonMode")]
    [InlineData("""{"Recognition": {"ApiKey": "test-key", "JsonMode": 1}}""", "JsonMode")]
    [InlineData("""{"Recognition": """, "appsettings.Local.json")]
    public void Load_InvalidLocalValue_ThrowsWithNameOfProblem(string local, string expectedInMessage)
    {
        // Arrange
        using var directory = new TempSettingsDirectory().WithShared(Shared).WithLocal(local);

        // Act
        var error = Assert.Throws<InvalidOperationException>(() => SettingsLoader.Load(directory.Path));

        // Assert
        Assert.Contains(expectedInMessage, error.Message, StringComparison.Ordinal);
    }
}
