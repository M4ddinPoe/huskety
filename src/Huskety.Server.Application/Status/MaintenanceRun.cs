namespace Huskety.Server.Application.Status;

/// <summary>Ein Lauf der taeglichen Aufraeumarbeit. <see cref="ErrorKind"/> ist nur die Fehlerart, nie ein Inhalt.</summary>
public sealed record MaintenanceRun(DateTimeOffset FinishedAt, bool Succeeded, string? ErrorKind);
