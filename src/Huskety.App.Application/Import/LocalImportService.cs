using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;

namespace Huskety.App.Application.Import;

/// <summary>
/// Import im lokalen Modus (US-702c): liest und prueft die Datei wie der Server (US-702a) und legt alles in einer
/// SQLite-Transaktion an. Vorhandenes wird nie ueberschrieben. Danach plant Android die Erinnerungen neu (<paramref name="signal"/>).
/// </summary>
internal sealed class LocalImportService(
    ILocalImportStore store,
    WriteGate gate,
    TimeProvider time,
    LocalDataSignal? signal = null)
{
    public async Task<ImportOutcome> ImportAsync(ReadOnlyMemory<byte> file, CancellationToken cancellationToken)
    {
        var (export, status) = LocalImportReader.Read(file);
        if (export is null)
        {
            return new ImportOutcome(status, null);
        }

        if (!LocalImportValidator.IsValid(export))
        {
            return new ImportOutcome(ImportStatus.Invalid, null);
        }

        var counts = await gate.RunAsync(
            () => store.ImportAsync(
                LocalImportPlan.IdsOf(export), targets => LocalImportPlan.Build(export, targets), time.GetUtcNow(), cancellationToken),
            cancellationToken);
        signal?.Raise();
        return new ImportOutcome(ImportStatus.Ok, counts);
    }
}
