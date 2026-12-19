namespace Huskety.Poc.Handwriting.Tests;

public sealed class PocRunnerTests
{
    private static readonly PocSettings Settings = new(
        new Uri("https://api.example.test/v1/"), "test-model", "test-key", "Lies den Zettel.", true, "photos", "output");

    [Fact]
    public async Task ProcessPhotosAsync_FirstResponseHasEmptyChoices_ContinuesWithNextPhoto()
    {
        // Arrange
        using var directory = new TempSettingsDirectory();
        var photos = new[] { CreatePhoto(directory, "a.png"), CreatePhoto(directory, "b.png") };
        using var http = new HttpClient(new StubHttpMessageHandler(
            """{"choices": []}""",
            """{"choices": [{"message": {"content": "{\"lines\": [\"Milch\"]}"}}]}"""));
        var client = new RecognitionClient(http, Settings);

        // Act
        var succeeded = await PocRunner.ProcessPhotosAsync(
            client, Settings.Model, photos, directory.Path, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(1, succeeded);
        Assert.False(File.Exists(Path.Combine(directory.Path, "a.png.json")));
        Assert.True(File.Exists(Path.Combine(directory.Path, "b.png.json")));
    }

    private static Photo CreatePhoto(TempSettingsDirectory directory, string name)
    {
        var path = Path.Combine(directory.Path, name);
        File.WriteAllBytes(path, [0x89, 0x50, 0x4E, 0x47]);
        return new Photo(path, "image/png");
    }
}
