namespace Huskety.Poc.Handwriting.Tests;

public sealed class RecognizedLinesParserTests
{
    [Fact]
    public void Parse_JsonObjectWithLines_ReturnsTrimmedNonEmptyLines()
    {
        // Arrange
        const string content = """{"lines": [" Milch ", "", "  ", "Grüße"]}""";

        // Act
        var lines = RecognizedLinesParser.Parse(content);

        // Assert
        Assert.Equal(["Milch", "Grüße"], lines);
    }

    [Fact]
    public void Parse_JsonInCodeFence_ReturnsLinesFromJson()
    {
        // Arrange
        const string content = "```json\n{\"lines\": [\"eins\", \"zwei\"]}\n```";

        // Act
        var lines = RecognizedLinesParser.Parse(content);

        // Assert
        Assert.Equal(["eins", "zwei"], lines);
    }

    [Fact]
    public void Parse_PlainText_ReturnsOneEntryPerTextLine()
    {
        // Arrange
        const string content = "Milch\r\n\r\nZahnarzt anrufen\n";

        // Act
        var lines = RecognizedLinesParser.Parse(content);

        // Assert
        Assert.Equal(["Milch", "Zahnarzt anrufen"], lines);
    }

    [Theory]
    [InlineData("""["Milch"]""")]
    [InlineData("\"Milch\"")]
    [InlineData("42")]
    public void Parse_JsonThatIsNoObject_FallsBackToPlainText(string content)
    {
        // Act
        var lines = RecognizedLinesParser.Parse(content);

        // Assert
        Assert.Equal([content], lines);
    }

    [Fact]
    public void Parse_JsonObjectWithoutLines_FallsBackToPlainText()
    {
        // Arrange
        const string content = """{"text": "Milch"}""";

        // Act
        var lines = RecognizedLinesParser.Parse(content);

        // Assert
        Assert.Equal([content], lines);
    }

    [Fact]
    public void Parse_LinesWithNonStringItems_KeepsTheirTextForm()
    {
        // Arrange
        const string content = """{"lines": ["Eier", 6, null]}""";

        // Act
        var lines = RecognizedLinesParser.Parse(content);

        // Assert
        Assert.Equal(["Eier", "6"], lines);
    }
}
