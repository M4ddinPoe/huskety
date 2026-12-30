using System.Globalization;
using Huskety.App.Application.Scan;

namespace Huskety.App.ViewModels.Scan;

/// <summary>Ein Vorschlag in der einfachen Liste nach dem Scan; bearbeiten und speichern folgt mit der Pruefansicht (US-604).</summary>
public sealed class ScanSuggestionItemViewModel(ScanSuggestionDto suggestion)
{
    public string Title { get; } = suggestion.Title;

    /// <summary>Die Faelligkeit im kurzen Datumsformat der App-Sprache; leer ohne Datum.</summary>
    public string DueText { get; } = suggestion.DueDate?.ToString("d", CultureInfo.CurrentCulture) ?? string.Empty;

    public bool HasDue => DueText.Length > 0;
}
