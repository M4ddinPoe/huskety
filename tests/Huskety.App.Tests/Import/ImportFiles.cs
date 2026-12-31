using System.Text;

namespace Huskety.App.Tests.Import;

/// <summary>Kleine Exportdateien ohne echte Daten.</summary>
internal static class ImportFiles
{
    private const string _inbox = """{"id":"0190f0a0-0000-7000-8000-000000000001","name":"Inbox","isInbox":true}""";
    private const string _list = """{"id":"0190f0a0-0000-7000-8000-000000000002","name":"Einkauf","isInbox":false}""";
    private const string _task = """{"id":"0190f0a0-0000-7000-8000-000000000003","title":"Brot"}""";

    /// <summary>Eingang, zwei Listen und drei Aufgaben.</summary>
    public static byte[] Valid(int version = 1) => Encoding.UTF8.GetBytes(
        $$"""{"format":"huskety-export","formatVersion":{{version}},"folders":[],"lists":[{{_inbox}},{{_list}},{{_list}}],"tasks":[{{_task}},{{_task}},{{_task}}]}""");
}
