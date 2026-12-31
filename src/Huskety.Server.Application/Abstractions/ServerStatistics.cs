namespace Huskety.Server.Application.Abstractions;

/// <summary>Kennzahlen der Datenbank: Zahl der Konten, Groesse in Byte und Konten, deren letzte ntfy-Zustellung fehlschlug.</summary>
public sealed record ServerStatistics(int AccountCount, long DatabaseSizeBytes, int NtfyErrorAccountCount);
