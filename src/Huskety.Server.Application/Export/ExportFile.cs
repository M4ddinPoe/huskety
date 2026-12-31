using Huskety.Contracts.Export;

namespace Huskety.Server.Application.Export;

/// <summary>Ein fertiger Export mit dem Dateinamen, unter dem er heruntergeladen wird.</summary>
public sealed record ExportFile(string FileName, HusketyExport Data);
