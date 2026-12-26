namespace Huskety.Contracts;

/// <summary>JSON Merge Patch (<c>application/merge-patch+json</c>). <c>TimeZone: null</c> setzt auf die Standardzeitzone des Servers zurueck.</summary>
public sealed record AccountPatchRequest(string? TimeZone);
