using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>
/// Teilt die Aufgaben einer Liste in offene und erledigte Zeilen. Die Zeilen sind dieselben Objekte wie in der
/// Gesamtliste, in deren Reihenfolge; ein Haekchen verschiebt eine Zeile sofort in den anderen Bereich.
/// </summary>
public sealed partial class TaskSections : ObservableObject
{
    private readonly ObservableCollection<TaskItemViewModel> _all;
    private readonly HashSet<TaskItemViewModel> _watched = [];

    public TaskSections(ObservableCollection<TaskItemViewModel> all)
    {
        _all = all;
        all.CollectionChanged += (_, _) => Sync();
        Sync();
    }

    public ObservableCollection<TaskItemViewModel> Open { get; } = [];

    public ObservableCollection<TaskItemViewModel> Done { get; } = [];

    public int DoneCount => Done.Count;

    public bool HasDone => Done.Count > 0;

    private void Sync()
    {
        foreach (var gone in _watched.Where(item => !_all.Contains(item)).ToList())
        {
            gone.PropertyChanged -= OnItemChanged;
            _watched.Remove(gone);
        }

        foreach (var item in _all.Where(_watched.Add))
        {
            item.PropertyChanged += OnItemChanged;
        }

        Refresh();
    }

    private void OnItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TaskItemViewModel.IsCompleted))
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        Apply(Open, _all.Where(item => !item.IsCompleted).ToList());
        Apply(Done, _all.Where(item => item.IsCompleted).ToList());
        OnPropertyChanged(nameof(DoneCount));
        OnPropertyChanged(nameof(HasDone));
    }

    private static void Apply(ObservableCollection<TaskItemViewModel> target, List<TaskItemViewModel> wanted)
    {
        var keep = wanted.ToHashSet();
        for (var i = target.Count - 1; i >= 0; i--)
        {
            if (!keep.Contains(target[i]))
            {
                target.RemoveAt(i);
            }
        }

        for (var i = 0; i < wanted.Count; i++)
        {
            if (i < target.Count && ReferenceEquals(target[i], wanted[i]))
            {
                continue;
            }

            var current = target.IndexOf(wanted[i]);
            if (current < 0)
            {
                target.Insert(i, wanted[i]);
            }
            else
            {
                target.Move(current, i);
            }
        }
    }
}
