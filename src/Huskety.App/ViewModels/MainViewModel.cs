using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Resources;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Tasks;
using Huskety.App.ViewModels.Today;

namespace Huskety.App.ViewModels;

/// <summary>Hauptfenster der App. Weitere Bereiche folgen mit den naechsten Stories.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    private ListItemViewModel? _shown;
    private bool _reverting;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWide))]
    [NotifyPropertyChangedFor(nameof(SidebarColumnSpan))]
    [NotifyPropertyChangedFor(nameof(ShowSidebar))]
    [NotifyPropertyChangedFor(nameof(ShowEditor))]
    [NotifyPropertyChangedFor(nameof(ShowPlaceholder))]
    [NotifyPropertyChangedFor(nameof(ShowBack))]
    private bool _isNarrow;

    public MainViewModel(ListsViewModel lists, TasksViewModel tasks, TodayViewModel? today = null)
    {
        Lists = lists;
        Tasks = tasks;
        Today = today;
        Lists.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ListsViewModel.Selected))
            {
                OnListSelected();
            }
        };
        Tasks.CountChanged += Lists.ApplyCount;
        Lists.Reloaded += UpdateTargets;
        UpdateTargets();
        AttachToday();
    }

    public string Title { get; } = Strings.AppTitle;

    public string EmptyStateText { get; } = Strings.EmptyStateText;

    public ListsViewModel Lists { get; }

    public TasksViewModel Tasks { get; }

    /// <summary>Die Ansicht "Heute"; null, wenn die App ohne sie zusammengesetzt wurde.</summary>
    public TodayViewModel? Today { get; }

    public bool IsWide => !IsNarrow;

    private bool IsTodayShown => Today is { IsSelected: true };

    /// <summary>Schmal belegt die Seitenleiste beide Spalten, breit nur die erste.</summary>
    public int SidebarColumnSpan => IsNarrow ? 2 : 1;

    /// <summary>Schmal (Smartphone): immer nur eine Seite, entweder Listen oder Inhalt.</summary>
    public bool ShowSidebar => !IsNarrow || (Lists.Selected is null && !IsTodayShown);

    public bool ShowEditor => Lists.Selected is not null;

    public bool ShowToday => IsTodayShown;

    /// <summary>Der Eingang hat keine Listeneinstellungen.</summary>
    public bool ShowSettings => Lists.Selected is { IsInbox: false };

    public bool ShowPlaceholder => !IsNarrow && Lists.Selected is null && !IsTodayShown;

    public bool ShowBack => IsNarrow && (Lists.Selected is not null || IsTodayShown);

    /// <summary>Zeigt die gewaehlte Liste; scheitert das Speichern offener Notizen, wird die Auswahl auf die noch angezeigte Liste zurueckgesetzt.</summary>
    private async Task ShowSelectedAsync()
    {
        if (_reverting)
        {
            return;
        }

        var selected = Lists.Selected;
        var result = await Tasks.ShowAsync(selected?.Id, selected?.Name ?? string.Empty);
        if (result == ShowResult.Superseded || Lists.Selected != selected)
        {
            return;
        }

        if (result == ShowResult.Shown)
        {
            _shown = selected;
            return;
        }

        _reverting = true;
        Lists.Selected = _shown;
        _reverting = false;
    }

    private void UpdateTargets() =>
        Tasks.SetTargets(Lists.AllLists.Select(list => new MoveTarget(list.Id, list.Name)));

    /// <summary>Eine Liste und "Heute" schliessen sich aus; beim Verlassen einer Liste stimmt der Zaehler von "Heute" evtl. nicht mehr.</summary>
    private void OnListSelected()
    {
        if (Lists.Selected is not null && Today is { IsSelected: true } today)
        {
            today.IsSelected = false;
        }

        NotifyShown();
        _ = ShowSelectedAsync();
        if (Today is not { IsSelected: true })
        {
            _ = Today?.ReloadAsync();
        }
    }

    private void NotifyShown()
    {
        OnPropertyChanged(nameof(ShowSidebar));
        OnPropertyChanged(nameof(ShowEditor));
        OnPropertyChanged(nameof(ShowToday));
        OnPropertyChanged(nameof(ShowSettings));
        OnPropertyChanged(nameof(ShowPlaceholder));
        OnPropertyChanged(nameof(ShowBack));
    }

    private void AttachToday()
    {
        if (Today is not { } today)
        {
            return;
        }

        Lists.Today = today;
        Tasks.CountChanged += (_, _) => _ = today.ReloadAsync();
        today.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(TodayViewModel.IsSelected))
            {
                NotifyShown();
            }
        };
        today.SelectRequested += () =>
        {
            today.IsSelected = true;
            Lists.Selected = null;
            _ = today.ReloadAsync();
        };
    }

    [RelayCommand]
    private void Back()
    {
        Lists.Selected = null;
        if (Today is { } today)
        {
            today.IsSelected = false;
        }
    }
}
