namespace Huskety.App.Application.Import;

/// <summary>
/// Eine gepruefte Importdatei vor dem Senden: Zahl der Listen (ohne den Eingang, wie in der Antwort des Servers) und der
/// Aufgaben. Die Zahlen sind 0, wenn <see cref="Status"/> nicht <see cref="ImportStatus.Ok"/> ist.
/// </summary>
public sealed record ImportPreview(ImportStatus Status, int Lists, int Tasks)
{
    public static ImportPreview Failure(ImportStatus status) => new(status, 0, 0);
}
