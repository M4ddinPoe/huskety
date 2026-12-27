namespace Huskety.Server.Application.Sync;

/// <summary>
/// Eine gepruefte Aenderung: entweder die Aktion, die sie auf den Eintrag anwendet, oder der Grund der Ablehnung.
/// <paramref name="Target"/> ist der Eintrag, auf den das Feld verweist; er muss dem Konto gehoeren.
/// </summary>
internal readonly record struct Prepared<T>(Action<T>? Apply, string? Reason, Reference? Target = null);
