using System.Text.Json.Serialization;

namespace Huskety.Server.Infrastructure.Ntfy;

/// <summary>Rumpf einer Veroeffentlichung per JSON (ntfy: "Publish as JSON").</summary>
internal sealed record NtfyPublish(
    [property: JsonPropertyName("topic")] string Topic,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("message")] string Message);
