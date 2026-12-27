namespace Huskety.Contracts;

/// <summary><c>TimeZone</c> ist der gesetzte IANA-Name (oder leer), <c>EffectiveTimeZone</c> der, der tatsaechlich gilt.</summary>
public sealed record AccountResponse(string? TimeZone, string EffectiveTimeZone);
