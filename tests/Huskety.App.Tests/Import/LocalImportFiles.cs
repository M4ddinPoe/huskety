using System.Text;
using Huskety.Contracts.Export;

namespace Huskety.App.Tests.Import;

/// <summary>Vollstaendige Exportdateien mit Ordner, Liste und Aufgaben, wahlweise mit genau einem Fehler.</summary>
internal static class LocalImportFiles
{
    /// <summary>Ein gueltiger Ordner, eine Liste und eine gueltige Aufgabe, dazu der Fehler <paramref name="broken"/>.</summary>
    public static byte[] WithBroken(string broken)
    {
        var inbox = Guid.CreateVersion7();
        var folder = Guid.CreateVersion7();
        var list = Guid.CreateVersion7();
        var valid = ImportFiles.Todo(Guid.CreateVersion7(), list, "Gueltig");
        ExportTask[] tasks = broken switch
        {
            "dueDate" => [valid, ImportFiles.Todo(Guid.CreateVersion7(), list, dueDate: "24.12.2026")],
            "duplicate" => [valid, valid],
            "uuid4" => [valid, ImportFiles.Todo(Guid.NewGuid(), list)],
            "variant" => [valid, ImportFiles.Todo(Guid.Parse("0190f0a0-0000-7000-0000-000000000003"), list)],
            "longTitle" => [valid, ImportFiles.Todo(Guid.CreateVersion7(), list, new string('x', 501))],
            _ => [valid],
        };
        var file = ImportFiles.Complete(ImportFiles.Export(
            [ImportFiles.Folder(folder)], [ImportFiles.Inbox(inbox), ImportFiles.List(list, folder)], tasks));
        var text = Encoding.UTF8.GetString(file);
        return broken switch
        {
            "unknownField" => Encoding.UTF8.GetBytes(text.Replace("\"format\":", "\"extra\":1,\"format\":", StringComparison.Ordinal)),
            "missingTitle" => Encoding.UTF8.GetBytes(text.Replace("\"title\":\"Gueltig\",", string.Empty, StringComparison.Ordinal)),
            _ => file,
        };
    }
}
