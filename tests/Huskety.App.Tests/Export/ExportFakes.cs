using Huskety.App.Application.Abstractions;
using Huskety.Contracts.Export;

namespace Huskety.App.Tests.Export;

/// <summary>Gefaelschter Export-Client: liefert einen kleinen gueltigen Export oder einen Fehler und zaehlt die Aufrufe.</summary>
internal sealed class FakeExportApi : IExportApi
{
    private static readonly Guid _inboxId = Guid.Parse("0190f0a0-0000-7000-8000-000000000001");
    private static readonly DateTime _at = new(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);

    public ApiFailure Failure { get; set; } = ApiFailure.None;

    public HusketyExport Export { get; set; } = new(
        ExportFormat.Name,
        ExportFormat.Version,
        _at,
        [],
        [new ExportList(_inboxId, "Inbox", true, null, null, null, "manual", 0, _at, _at)],
        [new ExportTask(Guid.Parse("0190f0a0-0000-7000-8000-000000000002"), _inboxId, "Vom Server", null, null, null, null, false, null, 0, _at, _at)]);

    /// <summary>Dateiname, den der Server per Content-Disposition nennt.</summary>
    public string? FileName { get; set; }

    public int Calls { get; private set; }

    /// <summary>Haelt den Aufruf an, bis der Test ihn freigibt.</summary>
    public TaskCompletionSource? Gate { get; set; }

    public async Task<ApiResult<ExportDownload>> ExportAsync(Uri server, string token, CancellationToken cancellationToken)
    {
        Calls++;
        if (Gate is { } gate)
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        return Failure == ApiFailure.None
            ? new ApiResult<ExportDownload>(new ExportDownload(Export, FileName), ApiFailure.None)
            : new ApiResult<ExportDownload>(null, Failure);
    }
}

/// <summary>Speichern-Dialog mit einstellbarem Verhalten; merkt sich Dateinamen und Inhalt.</summary>
internal sealed class FakeExportFileSaver : IExportFileSaver
{
    /// <summary>Wahr: Der Nutzer bricht den Dialog ab.</summary>
    public bool Cancel { get; set; }

    public Exception? Error { get; set; }

    public List<(string FileName, byte[] Content)> Saved { get; } = [];

    public int Calls { get; private set; }

    public Task<bool> SaveAsync(string fileName, ReadOnlyMemory<byte> content, CancellationToken cancellationToken)
    {
        Calls++;
        if (Error is { } error)
        {
            throw error;
        }

        if (Cancel)
        {
            return Task.FromResult(false);
        }

        Saved.Add((fileName, content.ToArray()));
        return Task.FromResult(true);
    }
}

/// <summary>Lokale Quelle, die nur zaehlt; mit Konto darf sie nie gefragt werden.</summary>
internal sealed class CountingLocalExportSource(ILocalExportSource inner) : ILocalExportSource
{
    public int Calls { get; private set; }

    public Task<HusketyExport> ReadAsync(DateTimeOffset exportedAt, CancellationToken cancellationToken)
    {
        Calls++;
        return inner.ReadAsync(exportedAt, cancellationToken);
    }
}
