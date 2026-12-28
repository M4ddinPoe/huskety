using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Notes;
using Huskety.Contracts;

namespace Huskety.App.Tests.Notes;

internal sealed class FakeNoteVersionApi : INoteVersionApi
{
    public List<NoteVersionResponse> Versions { get; } = [];

    public ApiFailure ListFailure { get; set; } = ApiFailure.None;

    public ApiFailure RestoreFailure { get; set; } = ApiFailure.None;

    public List<(Guid TaskId, Guid VersionId)> Restored { get; } = [];

    /// <summary>Wird beim Wiederherstellen aufgerufen, z. B. um den Abgleich nachzubilden.</summary>
    public Action? OnRestore { get; set; }

    /// <summary>Haelt das Laden an, bis der Test es freigibt; null laedt sofort.</summary>
    public TaskCompletionSource? ListGate { get; set; }

    public async Task<ApiResult<IReadOnlyList<NoteVersionResponse>>> ListNoteVersionsAsync(
        Uri server, string token, Guid taskId, CancellationToken cancellationToken)
    {
        var versions = Versions.ToList();
        if (ListGate is { } gate)
        {
            await gate.Task;
        }

        return ListFailure == ApiFailure.None
            ? new ApiResult<IReadOnlyList<NoteVersionResponse>>(versions, ApiFailure.None)
            : new ApiResult<IReadOnlyList<NoteVersionResponse>>(null, ListFailure);
    }

    public Task<ApiResult<bool>> RestoreNoteVersionAsync(
        Uri server, string token, Guid taskId, Guid versionId, CancellationToken cancellationToken)
    {
        if (RestoreFailure != ApiFailure.None)
        {
            return Task.FromResult(new ApiResult<bool>(false, RestoreFailure));
        }

        Restored.Add((taskId, versionId));
        OnRestore?.Invoke();
        return Task.FromResult(new ApiResult<bool>(true, ApiFailure.None));
    }

    public static NoteVersionResponse Version(string text, DateTimeOffset changedAt, string? device = "Laptop") =>
        new(Guid.CreateVersion7(), text, changedAt, Guid.CreateVersion7().ToString("D"), device, changedAt.AddDays(30));
}

internal sealed class FakeNoteVersionCounts : INoteVersionCounts
{
    public int Count { get; set; }

    public Task<int> GetAsync(Guid taskId, CancellationToken cancellationToken) => Task.FromResult(Count);
}

/// <summary>Notizdienst im Speicher, der Speichern und Laden in <see cref="Calls"/> mitschreibt.</summary>
internal sealed class MemoryNoteService : INoteService
{
    public string Text { get; set; } = string.Empty;

    public List<string> Calls { get; } = [];

    public Task<string> GetAsync(Guid taskId, CancellationToken cancellationToken)
    {
        Calls.Add("get");
        return Task.FromResult(Text);
    }

    public Task<bool> SaveAsync(Guid taskId, string text, CancellationToken cancellationToken)
    {
        Calls.Add("save:" + text);
        Text = text;
        return Task.FromResult(text.Length > 0);
    }
}
