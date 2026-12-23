using Huskety.App.Application.Today;

namespace Huskety.App.Tests.Today;

/// <summary>Simuliert einen Fehler beim Laden der Ansicht "Heute".</summary>
internal sealed class FailingTodayService : ITodayService
{
    public Task<IReadOnlyList<TodayTaskDto>> GetTodayAsync(CancellationToken cancellationToken) =>
        throw new InvalidOperationException("Laden fehlgeschlagen.");
}
