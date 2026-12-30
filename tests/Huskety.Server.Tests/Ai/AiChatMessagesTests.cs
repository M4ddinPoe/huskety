using System.Text;
using Huskety.Server.Infrastructure.Ai;

namespace Huskety.Server.Tests.Ai;

public sealed class AiChatMessagesTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<string?> ContentOf(string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        return await AiChatMessages.ContentAsync(content, Ct);
    }

    [Theory]
    [InlineData("https://ki.example/v1", "https://ki.example/v1/chat/completions")]
    [InlineData("https://ki.example/v1/", "https://ki.example/v1/chat/completions")]
    public void CompletionsUrl_MitUndOhneSchraegstrich_HaengtDenPfadAn(string baseUrl, string expected)
    {
        Assert.Equal(new Uri(expected), AiChatMessages.CompletionsUrl(new Uri(baseUrl)));
    }

    [Fact]
    public async Task ContentAsync_TextAlsZeichenkette_LiefertIhn()
    {
        Assert.Equal("hallo", await ContentOf("""{"choices":[{"message":{"content":"hallo"}}]}"""));
    }

    [Fact]
    public async Task ContentAsync_TextInTeilen_FuegtDieTextteileZusammen()
    {
        Assert.Equal("ab", await ContentOf("""{"choices":[{"message":{"content":[{"type":"text","text":"a"},{"x":1},{"text":"b"}]}}]}"""));
    }

    [Fact]
    public async Task ContentAsync_InhaltNull_LiefertLeerenText()
    {
        Assert.Equal(string.Empty, await ContentOf("""{"choices":[{"message":{"content":null}}]}"""));
    }

    [Theory]
    [InlineData("kein json")]
    [InlineData("[]")]
    [InlineData("""{"choices":[]}""")]
    [InlineData("""{"choices":[{"message":{}}]}""")]
    [InlineData("""{"choices":[{"message":{"content":5}}]}""")]
    public async Task ContentAsync_FremdesFormat_LiefertNull(string body)
    {
        Assert.Null(await ContentOf(body));
    }
}
