namespace Huskety.Server.Api.Endpoints;

/// <summary>Fehlerantworten als Problem Details (RFC 9457) mit stabilem <c>type</c>.</summary>
internal static class ProblemResults
{
    public static IResult Create(int statusCode, string type, string title) =>
        Results.Problem(statusCode: statusCode, type: type, title: title);
}
