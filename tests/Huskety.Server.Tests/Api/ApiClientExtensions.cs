using System.Net.Http.Json;
using System.Text;
using Huskety.Contracts;

namespace Huskety.Server.Tests.Api;

internal static class ApiClientExtensions
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static string FolderUrl(Guid id) => $"{ApiRoutes.Folders}/{id}";

    public static string ListUrl(Guid id) => $"{ApiRoutes.Lists}/{id}";

    public static string TaskUrl(Guid id) => $"{ApiRoutes.Tasks}/{id}";

    public static Task<HttpResponseMessage> PatchJsonAsync(this HttpClient client, string url, string json)
    {
        var request = new HttpRequestMessage(HttpMethod.Patch, url)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/merge-patch+json"),
        };
        return client.SendAsync(request, Ct);
    }

    public static Task<HttpResponseMessage> PostEmptyAsync(this HttpClient client, string url) =>
        client.PostAsync(url, null, Ct);

    public static Task<HttpResponseMessage> GetApiAsync(this HttpClient client, string url) => client.GetAsync(url, Ct);

    public static Task<HttpResponseMessage> DeleteApiAsync(this HttpClient client, string url) => client.DeleteAsync(url, Ct);

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, $"Status {(int)response.StatusCode}");
        return (await response.Content.ReadFromJsonAsync<T>(Ct))!;
    }

    public static async Task<T> ReadAsync<T>(this Task<HttpResponseMessage> response) => await (await response).ReadAsync<T>();

    public static async Task<FolderResponse> NewFolderAsync(this HttpClient client, string name) =>
        await (await client.PostAsJsonAsync(ApiRoutes.Folders, new CreateFolderRequest(null, name, null), Ct)).ReadAsync<FolderResponse>();

    public static async Task<ListResponse> NewListAsync(this HttpClient client, string name, Guid? folderId = null) =>
        await (await client.PostAsJsonAsync(ApiRoutes.Lists, new CreateListRequest(null, name, folderId, null, null, null), Ct))
            .ReadAsync<ListResponse>();

    public static async Task<TaskResponse> NewTaskAsync(this HttpClient client, string title, Guid? listId = null) =>
        await (await client.PostAsJsonAsync(
            ApiRoutes.Tasks, new CreateTaskRequest(null, listId, title, null, null, null, null, null, null), Ct)).ReadAsync<TaskResponse>();

    public static async Task<string> ProblemTypeAsync(this HttpResponseMessage response)
    {
        using var document = await System.Text.Json.JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(Ct), cancellationToken: Ct);
        return document.RootElement.GetProperty("type").GetString()!;
    }
}
