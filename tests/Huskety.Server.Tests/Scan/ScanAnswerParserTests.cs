using Huskety.Contracts;
using Huskety.Server.Application.Scan;

namespace Huskety.Server.Tests.Scan;

public sealed class ScanAnswerParserTests
{
    [Fact]
    public void Parse_GueltigesJson_LiefertTitelUndDatum()
    {
        var items = ScanAnswerParser.Parse("""{"items":[{"title":"Milch kaufen","dueDate":"2027-01-15"},{"title":"Arzt anrufen"}]}""");

        Assert.Equal([new ScanItem("Milch kaufen", "2027-01-15"), new ScanItem("Arzt anrufen", null)], items);
    }

    [Fact]
    public void Parse_JsonImCodeblock_EntferntDenCodeblock()
    {
        var items = ScanAnswerParser.Parse("```json\n{\"items\":[{\"title\":\"Brot\"}]}\n```");

        Assert.Equal([new ScanItem("Brot", null)], items);
    }

    [Fact]
    public void Parse_ListeOhneHuelle_LiestDieEintraege()
    {
        var items = ScanAnswerParser.Parse("""[{"title":"Brot"},"Käse"]""");

        Assert.Equal([new ScanItem("Brot", null), new ScanItem("Käse", null)], items);
    }

    [Fact]
    public void Parse_KaputteAntwort_MachtJedeNichtLeereZeileZumTitel()
    {
        var items = ScanAnswerParser.Parse("Milch kaufen\r\n\n   \n  Arzt anrufen  \n{\"items\":");

        Assert.Equal(["Milch kaufen", "Arzt anrufen", "{\"items\":"], items.Select(item => item.Title));
        Assert.All(items, item => Assert.Null(item.DueDate));
    }

    [Fact]
    public void Parse_JsonMitFremderForm_MachtZeilenDaraus()
    {
        var items = ScanAnswerParser.Parse("""{"tasks":["Brot"]}""");

        Assert.Equal([new ScanItem("""{"tasks":["Brot"]}""", null)], items);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \n ")]
    [InlineData("""{"items":[]}""")]
    public void Parse_LeereAntwort_LiefertKeineVorschlaege(string? answer)
    {
        Assert.Empty(ScanAnswerParser.Parse(answer));
    }

    [Theory]
    [InlineData("2027-02-30")]
    [InlineData("15.01.2027")]
    [InlineData("2027-01-15T09:00")]
    public void Parse_UngueltigesDatum_BehaeltDenTitelOhneDatum(string dueDate)
    {
        var items = ScanAnswerParser.Parse($$"""{"items":[{"title":"Brot","dueDate":"{{dueDate}}"}]}""");

        Assert.Equal([new ScanItem("Brot", null)], items);
    }

    [Fact]
    public void Parse_LeereUndFehlendeTitel_FallenWeg()
    {
        var items = ScanAnswerParser.Parse("""{"items":[{"title":"  "},{"dueDate":"2027-01-15"},{"title":42},7,{"title":"Brot"}]}""");

        Assert.Equal([new ScanItem("Brot", null)], items);
    }

    [Fact]
    public void Parse_MehrAls50Vorschlaege_LiefertDieErsten50()
    {
        var json = $$"""{"items":[{{string.Join(',', Enumerable.Range(1, 60).Select(i => $$"""{"title":"Aufgabe {{i}}"}"""))}}]}""";

        var items = ScanAnswerParser.Parse(json);

        Assert.Equal(ScanAnswerParser.MaxItems, items.Count);
        Assert.Equal("Aufgabe 50", items[^1].Title);
    }

    [Fact]
    public void Parse_MehrAls50Zeilen_LiefertDieErsten50()
    {
        var items = ScanAnswerParser.Parse(string.Join('\n', Enumerable.Range(1, 60).Select(i => $"Zeile {i}")));

        Assert.Equal(ScanAnswerParser.MaxItems, items.Count);
    }

    [Fact]
    public void Parse_LangerTitel_WirdAuf200ZeichenGekuerzt()
    {
        var items = ScanAnswerParser.Parse(new string('a', 250));

        Assert.Equal(new string('a', 200), Assert.Single(items).Title);
    }

    [Fact]
    public void Parse_LangerTitelMitEmojiAnDerGrenze_TrenntKeinZeichenpaar()
    {
        var title = new string('a', 199) + "😀" + "bbb";

        var items = ScanAnswerParser.Parse($$"""{"items":[{"title":"{{title}}"}]}""");

        Assert.Equal(new string('a', 199), Assert.Single(items).Title);
    }
}
