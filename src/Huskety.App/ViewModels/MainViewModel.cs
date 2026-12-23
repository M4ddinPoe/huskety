using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Resources;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Tasks;
using Huskety.App.ViewModels.Today;
using Huskety.App.ViewModels.Trash;

namespace Huskety.App.ViewModels;

/// <summary>Hauptfenster der App. Weitere Bereiche folgen mit den naechsten Stories.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly TaskPageLoader _loader;
    private Guid? _lastSelectedId;

    /// <summary>Unter 900 Breite liegen die Details ueber den Aufgaben statt daneben.</summary>
    [ObservableProperty]
    private bool _isCompact;

    /// <summary>Wahr, solange der Detailbereich die Einstellungen der Liste statt einer Aufgabe zeigt.</summary>
    [ObservableProperty]
    private bool _isSettingsOpen;

    [ObservableProperty]
    private bool _isNarrow;

    public MainViewModel(ListsViewModel lists, TasksViewModel tasks, TodayViewModel? today = null, TrashViewModel? trash = null)
    {
        Lists = lists;
        Tasks = tasks;
        Today = today;
        _loader = new TaskPageLoader(lists, tasks, today);
        Trash = trash;
        Lists.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ListsViewModel.Selected))
            {
                OnListSelected();
            }
        };
        Tasks.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(TasksViewModel.Selected))
            {
                OnTaskSelected();
            }
        };
        Tasks.CountChanged += Lists.ApplyCount;
        Lists.Reloaded += UpdateTargets;
        UpdateTargets();
        AttachToday();
        AttachTrash();
    }

    public string Title { get; } = Strings.AppTitle;

    public string EmptyStateText { get; } = Strings.EmptyStateText;

    public ListsViewModel Lists { get; }

    public TasksViewModel Tasks { get; }

    /// <summary>Die Ansicht "Heute"; null, wenn die App ohne sie zusammengesetzt wurde.</summary>
    public TodayViewModel? Today { get; }

    /// <summary>Der Papierkorb; null, wenn die App ohne ihn zusammengesetzt wurde.</summary>
    public TrashViewModel? Trash { get; }

    public bool IsWide => !IsNarrow;

    private bool IsTodayShown => Today is { IsSelected: true };

    private bool IsTrashShown => Trash is { IsSelected: true };

    /// <summary>Schmal belegt die Seitenleiste beide Spalten, breit nur die erste.</summary>
    public int SidebarColumnSpan => IsNarrow ? 2 : 1;

    /// <summary>Schmal (Smartphone): immer nur eine Seite, entweder Listen oder Inhalt.</summary>
    public bool ShowSidebar => !IsNarrow || (Lists.Selected is null && !IsTodayShown && !IsTrashShown);

    public bool ShowEditor => Lists.Selected is not null;

    public bool ShowToday => IsTodayShown;

    public bool ShowTrash => IsTrashShown;

    /// <summary>Der Eingang hat keine Listeneinstellungen.</summary>
    public bool ShowSettings => Lists.Selected is { IsInbox: false };

    public bool ShowPlaceholder => !IsNarrow && Lists.Selected is null && !IsTodayShown && !IsTrashShown;

    /// <summary>Die Einstellungen der gewaehlten Liste im Detailbereich.</summary>
    public bool ShowSettingsPanel => IsSettingsOpen && ShowSettings;

    public bool ShowTaskDetails => Tasks.Selected is not null && !ShowSettingsPanel;

    public bool ShowDetails => ShowTaskDetails || ShowSettingsPanel;

    /// <summary>Breit bekommen die Details eine eigene Spalte, sonst liegen sie ueber den Aufgaben.</summary>
    public int DetailsColumn => IsCompact ? 1 : 2;

    /// <summary>Schmal verdecken die Details die Aufgaben ganz.</summary>
    public bool ShowTasksPage => ShowEditor && !(IsNarrow && ShowDetails);

    public bool ShowTodayPage => ShowToday && !(IsNarrow && ShowDetails);

    /// <summary>Der aktive Tab der schmalen Ansicht: "Heute" oder "Listen".</summary>
    public bool IsListsTab => !IsTodayShown;

    public bool ShowBack => IsNarrow && (Lists.Selected is not null || IsTodayShown || IsTrashShown);

    partial void OnIsCompactChanged(bool value) => NotifyShown();

    partial void OnIsNarrowChanged(bool value) => NotifyShown();

    partial void OnIsSettingsOpenChanged(bool value) => NotifyShown();

    private void OnTaskSelected()
    {
        if (Tasks.Selected is not null)
        {
            IsSettingsOpen = false;
        }

        Today?.MarkOpen(Tasks.Selected?.Id);
        NotifyShown();
    }

    private void UpdateTargets() =>
        Tasks.SetTargets(Lists.AllLists.Select(list => new MoveTarget(list.Id, list.Name)));

    /// <summary>Eine Liste und "Heute" schliessen sich aus; beim Verlassen einer Liste stimmt der Zaehler von "Heute" evtl. nicht mehr.</summary>
    private void OnListSelected()
    {
        if (Lists.Selected is not null)
        {
            DeselectSmartViews();
        }

        var sameList = Lists.Selected is { } list && list.Id == _lastSelectedId;
        _lastSelectedId = Lists.Selected?.Id;
        if (sameList && Lists.Selected is { } renamed)
        {
            // Nur die Uebersicht wurde neu aufgebaut (Umsortieren, Umbenennen); offene Details bleiben stehen.
            Tasks.ListName = renamed.Name;
            NotifyShown();
            return;
        }

        IsSettingsOpen = false;
        NotifyShown();
        _ = _loader.ShowSelectedAsync();
        if (Today is not { IsSelected: true })
        {
            _ = Today?.ReloadAsync();
        }
    }

    /// <summary>Welche Bereiche sichtbar sind, haengt voneinander ab; der leere Name aktualisiert alle Bindungen.</summary>
    private void NotifyShown() => OnPropertyChanged(string.Empty);

    private void AttachToday()
    {
        if (Today is not { } today)
        {
            return;
        }

        Lists.Today = today;
        Tasks.CountChanged += (_, _) => _ = today.ReloadAsync();
        Tasks.Mutated += () => _ = today.ReloadAsync();
        today.OpenRequested += item => _ = _loader.OpenFromTodayAsync(item);
        today.Completed += id =>
        {
            if (Tasks.Selected?.Id == id)
            {
                Tasks.Selected = null;
            }
        };
        today.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(TodayViewModel.IsSelected))
            {
                NotifyShown();
            }
        };
        today.SelectRequested += () =>
        {
            CloseDetails();
            today.IsSelected = true;
            Lists.Selected = null;
            _ = today.ReloadAsync();
        };
    }

    /// <summary>Oeffnet oder schliesst die Einstellungen der gewaehlten Liste im Detailbereich.</summary>
    [RelayCommand]
    private void ToggleSettings()
    {
        var open = !IsSettingsOpen;
        Tasks.Selected = null;
        IsSettingsOpen = open;
    }

    [RelayCommand]
    private void CloseDetails()
    {
        IsSettingsOpen = false;
        Tasks.Selected = null;
    }

    /// <summary>Schmal: der Tab "Listen" fuehrt aus jeder Ebene zur Uebersicht.</summary>
    [RelayCommand]
    private void ShowLists() => LeavePage();

    /// <summary>Eine Ebene zurueck: erst die Details, dann die Liste oder "Heute".</summary>
    private void NotifyShown()
    {
        OnPropertyChanged(nameof(ShowSidebar));
        OnPropertyChanged(nameof(ShowEditor));
        OnPropertyChanged(nameof(ShowToday));
        OnPropertyChanged(nameof(ShowTrash));
        OnPropertyChanged(nameof(ShowSettings));
        OnPropertyChanged(nameof(ShowPlaceholder));
        OnPropertyChanged(nameof(ShowBack));
    }

    [RelayCommand]
    private void Back()
    {
        if (ShowDetails)
        {
            CloseDetails();
            return;
        }

        LeavePage();
    }

    private void LeavePage()
    {
        CloseDetails();
        Lists.Selected = null;
        DeselectSmartViews();
    }
}
