using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Scan;
using Huskety.App.Application.Tasks;

namespace Huskety.App.ViewModels.Scan;

/// <summary>Ein Vorschlag in der Pruefansicht (US-604): Titel bearbeiten, Datum aendern oder entfernen, abwaehlen.</summary>
public sealed partial class ScanSuggestionItemViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isChosen = true;

    [ObservableProperty]
    private string _title;

    /// <summary>Das Datum fuer den <c>DatePicker</c>; nur der Tag zaehlt, der Versatz spielt keine Rolle.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDue))]
    private DateTimeOffset? _due;

    public ScanSuggestionItemViewModel(ScanSuggestionDto suggestion)
    {
        _title = Limit(suggestion.Title);
        _due = suggestion.DueDate is { } day ? new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) : null;
    }

    public int MaxTitleLength { get; } = ITaskService.MaxTitleLength;

    public bool HasDue => Due is not null;

    /// <summary>Der Tag der Faelligkeit als Wanduhrzeit; null ohne Datum.</summary>
    public DateOnly? DueDate => Due is { } value ? DateOnly.FromDateTime(value.DateTime) : null;

    /// <summary>Ein gewaehlter Vorschlag braucht einen Titel, sonst laesst er sich nicht anlegen.</summary>
    public bool IsValid => !IsChosen || !string.IsNullOrWhiteSpace(Title);

    [RelayCommand]
    private void RemoveDue() => Due = null;

    private static string Limit(string title) =>
        title.Length <= ITaskService.MaxTitleLength ? title : title[..ITaskService.MaxTitleLength];
}
