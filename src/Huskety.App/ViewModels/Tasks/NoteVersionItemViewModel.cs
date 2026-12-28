using System.Globalization;
using Huskety.App.Application.Notes;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>Eine Fassung in der Liste: Geraet, Datum und erste Zeile; der volle Text fuer den Vergleich.</summary>
public sealed class NoteVersionItemViewModel(NoteVersionDto version)
{
    public Guid Id { get; } = version.Id;

    public string Text { get; } = version.Text;

    public string DeviceText { get; } = string.IsNullOrWhiteSpace(version.DeviceName)
        ? Strings.NoteVersionUnknownDevice
        : version.DeviceName;

    /// <summary>Datum und Uhrzeit in der Ortszeit des Geraets, z. B. "28.12.2026 11:05".</summary>
    public string DateText { get; } = version.ChangedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);

    public string FirstLine { get; } = FirstLineOf(version.Text);

    private static string FirstLineOf(string text)
    {
        var line = text.Split('\n').Select(part => part.Trim()).FirstOrDefault(part => part.Length > 0);
        return line ?? Strings.NoteVersionEmpty;
    }
}
