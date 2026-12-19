using System.Text.Json;

namespace Huskety.Poc.Handwriting.Tests;

public sealed class ChatResponseReaderTests
{
    [Fact]
    public void ReadContent_ValidResponse_ReturnsMessageContent()
    {
        // Arrange
        const string body = """{"choices": [{"message": {"role": "assistant", "content": "Milch"}}]}""";

        // Act
        var content = ChatResponseReader.ReadContent(body);

        // Assert
        Assert.Equal("Milch", content);
    }

    [Theory]
    [InlineData("""{"choices": []}""")]
    [InlineData("""{"choices": {"message": {"content": "Milch"}}}""")]
    [InlineData("""{"choices": ["Milch"]}""")]
    [InlineData("""{"choices": [{"message": "Milch"}]}""")]
    [InlineData("""{"choices": [{"message": {"content": ["Milch"]}}]}""")]
    [InlineData("""{"choices": [{"message": {"content": 5}}]}""")]
    [InlineData("""[]""")]
    public void ReadContent_UnexpectedStructure_ThrowsInvalidDataException(string body)
    {
        // Act
        var error = Assert.Throws<InvalidDataException>(() => ChatResponseReader.ReadContent(body));

        // Assert
        Assert.Contains("choices[0].message.content", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadContent_NoJson_ThrowsJsonException()
    {
        // Act
        var error = Record.Exception(() => ChatResponseReader.ReadContent("<html>Bad Gateway</html>"));

        // Assert
        Assert.IsAssignableFrom<JsonException>(error);
    }
}
