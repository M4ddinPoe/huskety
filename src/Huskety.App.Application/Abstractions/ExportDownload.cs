using Huskety.Contracts.Export;

namespace Huskety.App.Application.Abstractions;

/// <summary>Der heruntergeladene Export samt Dateiname aus <c>Content-Disposition</c> (Datum in der Zeitzone des Kontos), falls der Server einen nannte.</summary>
public sealed record ExportDownload(HusketyExport Export, string? FileName);
