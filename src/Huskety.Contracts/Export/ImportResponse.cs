namespace Huskety.Contracts.Export;

/// <summary>Antwort auf <c>POST /api/v1/import</c>: je Art die Zahl der importierten und der uebersprungenen Eintraege. Der Eingang zaehlt nicht mit.</summary>
public sealed record ImportResponse(ImportCount Folders, ImportCount Lists, ImportCount Tasks);
