namespace Huskety.Server.Application.Sync;

/// <summary>Eine gepruefte Aenderung: entweder die Aktion, die sie auf den Eintrag anwendet, oder der Grund der Ablehnung.</summary>
internal readonly record struct Prepared<T>(Action<T>? Apply, string? Reason);
