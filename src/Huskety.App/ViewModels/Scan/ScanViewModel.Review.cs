using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Scan;
using Huskety.App.Resources;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.ViewModels.Scan;

/// <summary>
/// Die Pruefansicht (US-604): Vorschlaege bearbeiten, abwaehlen, eine Zielliste waehlen und die gewaehlten ueber die normalen
/// Use Cases anlegen, also zuerst lokal und danach mit Abgleich. "Verwerfen" speichert nichts.
/// </summary>
public sealed partial class ScanViewModel
{
    private Guid? _preferredTarget;
    private Guid? _fallbackTarget;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ApplyCommand))]
    private MoveTarget? _target;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowChoices))]
    private bool _nothingFound;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ApplyCommand), nameof(DiscardCommand))]
    [NotifyPropertyChangedFor(nameof(CanEdit))]
    private bool _isSaving;

    /// <summary>Erfolgsmeldung nach dem Uebernehmen, z. B. "3 Aufgaben in Einkauf uebernommen"; sonst leer.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSaved))]
    private string _savedText = string.Empty;

    /// <summary>Alle Listen samt Eingang, in die die Vorschlaege uebernommen werden koennen.</summary>
    public ObservableCollection<MoveTarget> Targets { get; } = [];

    public bool ShowSaved => SavedText.Length > 0;

    /// <summary>Waehrend des Speicherns laesst sich nichts bearbeiten.</summary>
    public bool CanEdit => !IsSaving;

    /// <summary>Wird ausgeloest, wenn mindestens eine Aufgabe angelegt wurde; das Hauptfenster laedt dann seine Ansichten neu.</summary>
    public event Action? TasksAdded;

    /// <summary>
    /// Uebernimmt die moeglichen Ziellisten. <paramref name="preferred"/> ist die zuletzt geoeffnete Liste,
    /// <paramref name="fallback"/> der Eingang. Eine waehrend der Pruefung gewaehlte Liste bleibt gewaehlt, solange es sie gibt.
    /// </summary>
    public void SetTargets(IEnumerable<MoveTarget> targets, Guid? preferred, Guid? fallback)
    {
        ArgumentNullException.ThrowIfNull(targets);
        var current = HasSuggestions ? Target?.Id : null;
        (_preferredTarget, _fallbackTarget) = (preferred, fallback);
        Targets.Clear();
        foreach (var target in targets)
        {
            Targets.Add(target);
        }

        Target = Find(current) ?? DefaultTarget();
    }

    [RelayCommand(CanExecute = nameof(CanApply))]
    private async Task ApplyAsync()
    {
        if (Target is not { } target)
        {
            return;
        }

        Message = string.Empty;
        IsSaving = true;
        var saved = 0;
        try
        {
            saved = await SaveChosenAsync(target.Id);
        }
        finally
        {
            IsSaving = false;
            if (saved > 0)
            {
                TasksAdded?.Invoke();
            }
        }

        Finish(target, saved);
    }

    /// <summary>Blieben gewaehlte Vorschlaege uebrig, scheiterte das Speichern; sonst schliesst die Pruefansicht mit Erfolg.</summary>
    private void Finish(MoveTarget target, int saved)
    {
        if (Suggestions.Any(item => item.IsChosen))
        {
            Show(Strings.ScanSaveFailed, isError: true);
            return;
        }

        ClearSuggestions();
        SavedText = saved == 1
            ? Strings.Format(nameof(Strings.ScanSavedOne), target.Name)
            : Strings.Format(nameof(Strings.ScanSavedMany), saved, target.Name);
    }

    [RelayCommand(CanExecute = nameof(CanDiscard))]
    private void Discard() => ClearResult();

    /// <summary>"Neu scannen" nach "Nichts erkannt": mit Kamera wieder die Auswahl, ohne Kamera gleich die Dateiauswahl.</summary>
    [RelayCommand]
    private Task RescanAsync()
    {
        NothingFound = false;
        return CanTakePhoto ? Task.CompletedTask : GuardAsync(() => ScanFromAsync(photos.PickImageAsync));
    }

    private bool CanApply() =>
        !IsSaving && Target is not null && Suggestions.Any(item => item.IsChosen) && Suggestions.All(item => item.IsValid);

    private bool CanDiscard() => !IsSaving;

    private void BeginReview(IEnumerable<ScanSuggestionDto> suggestions)
    {
        foreach (var suggestion in suggestions)
        {
            var item = new ScanSuggestionItemViewModel(suggestion);
            item.PropertyChanged += OnSuggestionChanged;
            Suggestions.Add(item);
        }

        Target = DefaultTarget();
        NotifySuggestions();
    }

    private void Remove(ScanSuggestionItemViewModel item)
    {
        item.PropertyChanged -= OnSuggestionChanged;
        Suggestions.Remove(item);
        NotifySuggestions();
    }

    private void ClearSuggestions()
    {
        foreach (var item in Suggestions)
        {
            item.PropertyChanged -= OnSuggestionChanged;
        }

        Suggestions.Clear();
        NotifySuggestions();
    }

    private void OnSuggestionChanged(object? sender, PropertyChangedEventArgs args) => ApplyCommand.NotifyCanExecuteChanged();

    private void NotifySuggestions()
    {
        OnPropertyChanged(nameof(HasSuggestions));
        OnPropertyChanged(nameof(ShowChoices));
        ApplyCommand.NotifyCanExecuteChanged();
    }

    private MoveTarget? DefaultTarget() => Find(_preferredTarget) ?? Find(_fallbackTarget) ?? Targets.FirstOrDefault();

    private MoveTarget? Find(Guid? id) => id is null ? null : Targets.FirstOrDefault(target => target.Id == id);
}
