namespace Huskety.Server.Application.Ai;

/// <summary>Eingaben der Verwaltungsseite ohne den Schluessel (der wird getrennt uebergeben und landet so nie in <c>ToString</c>).</summary>
public sealed record AiAdminInput(string? BaseUrl, string? Model, bool AllowOwnProviders);
