using Huskety.App.Application.Abstractions;

namespace Huskety.App.Tests.Import;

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
