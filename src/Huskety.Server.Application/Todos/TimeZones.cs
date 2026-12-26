namespace Huskety.Server.Application.Todos;

internal static class TimeZones
{
    /// <summary>Sucht eine Zeitzone ueber ihren IANA-Namen. <c>null</c>, wenn es sie nicht gibt.</summary>
    public static TimeZoneInfo? Find(string? id) =>
        !string.IsNullOrWhiteSpace(id) && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? zone : null;

    /// <summary>Die Zeitzone des Kontos, sonst die Standardzeitzone des Servers, sonst UTC.</summary>
    public static TimeZoneInfo Effective(string? userZone, string defaultZone) =>
        Find(userZone) ?? Find(defaultZone) ?? TimeZoneInfo.Utc;
}
