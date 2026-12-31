using System.Text.Json.Nodes;

namespace Huskety.Server.Tests.Api;

/// <summary>Das Schema unter <c>docs/export/v1.schema.json</c> nimmt gueltige Exporte an und weist kaputte ab.</summary>
public sealed class ExportSchemaTests
{
    private const string _inbox = """
        {"id":"0190f0a0-0000-7000-8000-000000000001","name":"Inbox","isInbox":true,"folderId":null,"color":null,"icon":null,
         "sortMode":"manual","sortOrder":0,"createdAt":"2026-12-24T11:00:00Z","updatedAt":"2026-12-24T11:00:00Z"}
        """;

    private const string _task = """
        {"id":"0190f0a0-0000-7000-8000-000000000002","listId":"0190f0a0-0000-7000-8000-000000000001","title":"Milch",
         "note":null,"dueDate":"2026-12-24","dueTime":"09:00","reminderAt":"2026-12-24T08:30","completed":false,
         "completedAt":null,"sortOrder":3,"createdAt":"2026-12-24T11:00:00Z","updatedAt":"2026-12-24T11:00:00.123456Z"}
        """;

    private static JsonNode Export(string lists = _inbox, string task = _task) => JsonNode.Parse($$"""
        {"format":"huskety-export","formatVersion":1,"exportedAt":"2026-12-24T11:00:00Z","folders":[],"lists":[{{lists}}],"tasks":[{{task}}]}
        """)!;

    [Fact]
    public void Schema_GueltigerExport_WirdAngenommen() => ExportSchema.AssertValid(Export());

    [Theory]
    [InlineData("formatVersion", "2")]
    [InlineData("format", "\"andere\"")]
    [InlineData("exportedAt", "\"2026-12-24T11:00:00+01:00\"")]
    public void Schema_FalscherKopf_WirdAbgewiesen(string field, string value)
    {
        var export = Export();
        export[field] = JsonNode.Parse(value);

        Assert.False(ExportSchema.IsValid(export));
    }

    [Theory]
    [InlineData("completedAt", "\"2026-12-24T11:00:00Z\"")]
    [InlineData("dueDate", "\"24.12.2026\"")]
    [InlineData("reminderAt", "\"2026-12-24T08:30:00Z\"")]
    [InlineData("deleted", "true")]
    public void Schema_FalscheAufgabe_WirdAbgewiesen(string field, string value)
    {
        var export = Export();
        export["tasks"]![0]![field] = JsonNode.Parse(value);

        Assert.False(ExportSchema.IsValid(export));
    }

    [Fact]
    public void Schema_OhneEingang_WirdAbgewiesen()
    {
        var export = Export(lists: _inbox.Replace("\"isInbox\":true", "\"isInbox\":false", StringComparison.Ordinal));

        Assert.False(ExportSchema.IsValid(export));
    }
}
