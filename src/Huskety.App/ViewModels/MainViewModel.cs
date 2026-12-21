using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Resources;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Tasks;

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

    public MainViewModel(ListsViewModel lists, TasksViewModel tasks)
    {
        Lists = lists;
        Tasks = tasks;
        Lists.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ListsViewModel.Selected))
            {
                OnPropertyChanged(nameof(ShowSidebar));
                OnPropertyChanged(nameof(ShowEditor));
                OnPropertyChanged(nameof(ShowSettings));
                OnPropertyChanged(nameof(ShowPlaceholder));
                OnPropertyChanged(nameof(ShowBack));
                _ = ShowSelectedAsync();
            }
        };
        Tasks.CountChanged += Lists.ApplyCount;
        Lists.Reloaded += UpdateTargets;
        UpdateTargets();
    }

    public string Title { get; } = Strings.AppTitle;

    public string EmptyStateText { get; } = Strings.EmptyStateText;

    public ListsViewModel Lists { get; }

    public TasksViewModel Tasks { get; }

    public bool IsWide => !IsNarrow;

    /// <summary>Schmal belegt die Seitenleiste beide Spalten, breit nur die erste.</summary>
    public int SidebarColumnSpan => IsNarrow ? 2 : 1;

    /// <summary>Schmal (Smartphone): immer nur eine Seite, entweder Listen oder Editor.</summary>
    public bool ShowSidebar => !IsNarrow || Lists.Selected is null;

    public bool ShowEditor => Lists.Selected is not null;

    /// <summary>Der Eingang hat keine Listeneinstellungen.</summary>
    public bool ShowSettings => Lists.Selected is { IsInbox: false };

    public bool ShowPlaceholder => !IsNarrow && Lists.Selected is null;

    public bool ShowBack => IsNarrow && Lists.Selected is not null;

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

    [RelayCommand]
    private void Back() => Lists.Selected = null;
}
