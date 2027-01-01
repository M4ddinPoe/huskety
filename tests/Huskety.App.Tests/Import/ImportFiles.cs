using System.Text;
using System.Text.Json;
using Huskety.Contracts.Export;

namespace Huskety.App.Tests.Import;

/// <summary>Kleine Exportdateien ohne echte Daten.</summary>
internal static class ImportFiles
{
    private const string _inbox = """{"id":"0190f0a0-0000-7000-8000-000000000001","name":"Inbox","isInbox":true}""";
    private const string _list = """{"id":"0190f0a0-0000-7000-8000-000000000002","name":"Einkauf","isInbox":false}""";
    private const string _task = """{"id":"0190f0a0-0000-7000-8000-000000000003","title":"Brot"}""";

    private static readonly DateTime _at = new(2026, 3, 1, 10, 0, 0, DateTimeKind.Utc);

    /// <summary>Eingang, zwei Listen und drei Aufgaben.</summary>
    public static byte[] Valid(int version = 1) => Encoding.UTF8.GetBytes(
        $$"""{"format":"huskety-export","formatVersion":{{version}},"folders":[],"lists":[{{_inbox}},{{_list}},{{_list}}],"tasks":[{{_task}},{{_task}},{{_task}}]}""");

    /// <summary>Vollstaendiger Export mit allen Feldern, wie ihn App und Server schreiben.</summary>
    public static byte[] Complete(HusketyExport export) => JsonSerializer.SerializeToUtf8Bytes(export, JsonSerializerOptions.Web);

    public static HusketyExport Export(
        IReadOnlyList<ExportFolder> folders, IReadOnlyList<ExportList> lists, IReadOnlyList<ExportTask> tasks) =>
        new(ExportFormat.Name, ExportFormat.Version, _at, folders, lists, tasks);

    public static ExportFolder Folder(Guid id, string name = "Privat") => new(id, name, 0, _at, _at);

    public static ExportList Inbox(Guid id) => new(id, "Inbox", true, null, null, null, "manual", 0, _at, _at);

    public static ExportList List(Guid id, Guid? folderId = null, string name = "Einkauf") =>
        new(id, name, false, folderId, "green", "shopping-cart", "due", 1, _at, _at);

    public static ExportTask Todo(Guid id, Guid listId, string title = "Brot", string? dueDate = null) =>
        new(id, listId, title, null, dueDate, null, null, false, null, 0, _at, _at);

    /// <summary>Ein Eingang, eine Liste und zwei Aufgaben (eine im Eingang).</summary>
    public static byte[] Small()
    {
        var inbox = Guid.CreateVersion7();
        var list = Guid.CreateVersion7();
        return Complete(Export(
            [],
            [Inbox(inbox), List(list)],
            [Todo(Guid.CreateVersion7(), inbox), Todo(Guid.CreateVersion7(), list)]));
    }
}
