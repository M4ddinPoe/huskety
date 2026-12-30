namespace Huskety.Server.Application.Ai;

/// <summary>KI-Anbieter fuer die Verwaltungsseite. Enthaelt nie den Schluessel, nur ob einer gespeichert ist.</summary>
public sealed record AiAdminView(string BaseUrl, string? Model, bool HasKey, bool AllowOwnProviders);
