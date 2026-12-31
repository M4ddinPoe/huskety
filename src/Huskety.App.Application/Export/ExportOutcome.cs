namespace Huskety.App.Application.Export;

/// <summary>Ein vorbereiteter Export: Dateiname nach US-701a und der Inhalt als UTF-8-JSON; leer, wenn er nicht vorliegt.</summary>
public sealed record ExportOutcome(ExportStatus Status, string FileName, byte[] Content)
{
    public static ExportOutcome Failure(ExportStatus status) => new(status, string.Empty, []);
}
