namespace Huskety.App.Application.Tasks;

internal sealed partial class TaskService
{
    public async Task<bool> GetCompletedExpandedAsync(Guid listId, CancellationToken cancellationToken)
    {
        var list = await lists.FindAsync(listId, cancellationToken);
        return list is { Deleted.Value: false, CompletedExpanded.Value: true };
    }

    public Task SetCompletedExpandedAsync(Guid listId, bool expanded, CancellationToken cancellationToken) =>
        gate.RunAsync(async () =>
        {
            var list = await lists.FindAsync(listId, cancellationToken);
            if (list is null or { Deleted.Value: true })
            {
                throw new KeyNotFoundException("Liste nicht gefunden.");
            }

            if (list.CompletedExpanded.Value != expanded)
            {
                await lists.SaveAsync(list.SetCompletedExpanded(expanded, time.GetUtcNow()), cancellationToken);
            }

            return true;
        }, cancellationToken);
}
