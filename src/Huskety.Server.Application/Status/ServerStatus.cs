namespace Huskety.Server.Application.Status;

/// <summary>Zustand des Servers fuer die Verwaltungsseite. Enthaelt nur Zahlen, keine Inhalte der Konten.</summary>
public sealed record ServerStatus(
    string ServerVersion,
    int AccountCount,
    long DatabaseSizeBytes,
    int NtfyErrorAccountCount,
    MaintenanceRun? LastMaintenance);
