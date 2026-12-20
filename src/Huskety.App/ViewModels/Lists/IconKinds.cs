using Lucide.Avalonia;

namespace Huskety.App.ViewModels.Lists;

/// <summary>Uebersetzt den gespeicherten Symbolnamen in das Lucide-Symbol; Unbekanntes wird zur einfachen Liste.</summary>
internal static class IconKinds
{
    public static LucideIconKind Parse(string name) =>
        Enum.TryParse<LucideIconKind>(name, out var kind) ? kind : LucideIconKind.List;
}
