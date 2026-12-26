using System.Net.Http.Json;
using System.Text.Json;
using Huskety.Contracts;

namespace Huskety.Server.Tests.Api;

internal static class SyncClientExtensions
{
    public static readonly DateTimeOffset T0 = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

    public static SyncChange Change(string kind, Guid id, string field, object? value, DateTimeOffset at, Guid? changeId = null) =>
        new(changeId ?? Guid.NewGuid(), kind, id, field, JsonSerializer.SerializeToElement(value), at);

    public static SyncChange TaskChange(Guid id, string field, object? value, DateTimeOffset? at = null, Guid? changeId = null) =>
        Change(SyncKinds.Task, id, field, value, at ?? T0, changeId);

    public static async Task<HttpResponseMessage> PushRawAsync(this HttpClient client, string device, params SyncChange[] changes) =>
        await client.PostAsJsonAsync(ApiRoutes.SyncPush, new PushRequest(device, changes), TestContext.Current.CancellationToken);

    public static async Task<PushResponse> PushAsync(this HttpClient client, string device, params SyncChange[] changes) =>
        await client.PushRawAsync(device, changes).ReadAsync<PushResponse>();

    public static async Task<PullResponse> PullAsync(this HttpClient client, long cursor = 0, int? limit = null) =>
        await client.GetApiAsync($"{ApiRoutes.SyncPull}?cursor={cursor}" + (limit is { } size ? $"&limit={size}" : string.Empty))
            .ReadAsync<PullResponse>();

    public static string Text(this PulledChange change) => change.Value.GetString()!;

    public static PulledChange Field(this PullResponse pull, Guid id, string field) =>
        pull.Changes.Single(change => change.Id == id && change.Field == field);
}
