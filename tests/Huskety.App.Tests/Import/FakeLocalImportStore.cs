using Huskety.App.Application;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Import;
using Huskety.Contracts.Export;

namespace Huskety.App.Tests.Import;

/// <summary>Lokaler Speicher ohne SQLite: baut den Plan gegen einen leeren Bestand und merkt sich, wie oft importiert wurde.</summary>
internal sealed class FakeLocalImportStore : ILocalImportStore
{
    public int Imports { get; private set; }

    /// <summary>Der Use Case fuer den lokalen Modus mit diesem Speicher.</summary>
    public static LocalImportService Service(FakeLocalImportStore? store = null) =>
        new(store ?? new FakeLocalImportStore(), new WriteGate(), TimeProvider.System);

    public Task<ImportResponse> ImportAsync(
        IReadOnlyCollection<Guid> ids, Func<LocalImportTargets, LocalImportPlan> plan, DateTimeOffset now, CancellationToken cancellationToken)
    {
        Imports++;
        return Task.FromResult(plan(new LocalImportTargets(new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>())).Counts);
    }
}
