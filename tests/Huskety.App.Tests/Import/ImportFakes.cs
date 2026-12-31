using System.Text;
using Huskety.App.Application.Abstractions;
using Huskety.Contracts.Export;

namespace Huskety.App.Tests.Import;

/// <summary>Gefaelschter Import-Client: liefert Zahlen oder einen Fehler und merkt sich die gesendeten Dateien.</summary>
internal sealed class FakeImportApi : IImportApi
{
    public ApiFailure Failure { get; set; } = ApiFailure.None;

    public ImportResponse Response { get; set; } = new(new ImportCount(1, 0), new ImportCount(2, 1), new ImportCount(5, 3));

    public List<byte[]> Sent { get; } = [];

    /// <summary>Haelt den Aufruf an, bis der Test ihn freigibt.</summary>
    public TaskCompletionSource? Gate { get; set; }

    public async Task<ApiResult<ImportResponse>> ImportAsync(
        Uri server, string token, ReadOnlyMemory<byte> file, CancellationToken cancellationToken)
    {
        Sent.Add(file.ToArray());
        if (Gate is { } gate)
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        return Failure == ApiFailure.None
            ? new ApiResult<ImportResponse>(Response, ApiFailure.None)
            : new ApiResult<ImportResponse>(null, Failure);
    }
}

/// <summary>Dateiauswahl mit einstellbarem Ergebnis; merkt sich die verlangte Grenze.</summary>
internal sealed class FakeImportFilePicker : IImportFilePicker
{
    /// <summary>Die gewaehlte Datei; <c>null</c>: der Nutzer bricht ab.</summary>
    public byte[]? File { get; set; } = ImportFiles.Valid();

    public Exception? Error { get; set; }

    public int Calls { get; private set; }

    public int MaxBytes { get; private set; }

    public Task<byte[]?> PickAsync(int maxBytes, CancellationToken cancellationToken)
    {
        Calls++;
        MaxBytes = maxBytes;
        return Error is { } error ? Task.FromException<byte[]?>(error) : Task.FromResult(File);
    }
}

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
