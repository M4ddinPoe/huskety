using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Lists;
using Huskety.App.Resources;
using Lucide.Avalonia;

namespace Huskety.App.ViewModels.Lists;

/// <summary>Bearbeitet Name, Farbe und Symbol einer Liste und fuehrt durch das Loeschen.</summary>
public sealed partial class ListEditorViewModel : ObservableObject
{
    private static readonly IReadOnlyList<ColorChoice> _colors = ListPalette.Colors.Select(hex => new ColorChoice(hex)).ToList();
    private static readonly IReadOnlyList<IconChoice> _icons = ListPalette.Icons.Select(name => new IconChoice(name)).ToList();

    private readonly ListItemViewModel _item;
    private readonly IListService _service;
    private readonly Func<Guid?, Task> _reload;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewBrush))]
    [NotifyPropertyChangedFor(nameof(IsColorValid))]
    [NotifyPropertyChangedFor(nameof(UseDarkIcon))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _color;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewIcon))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _icon;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _name;

    [ObservableProperty]
    private bool _isConfirmingDelete;

    public ListEditorViewModel(ListItemViewModel item, IListService service, Func<Guid?, Task> reload)
    {
        _item = item;
        _service = service;
        _reload = reload;
        _name = item.Name;
        _color = item.Color;
        _icon = item.Icon;
    }

    public IReadOnlyList<ColorChoice> ColorChoices { get; } = _colors;

    public IReadOnlyList<IconChoice> IconChoices { get; } = _icons;

    public bool IsColorValid => ListPalette.IsValidColor(Color);

    public IBrush PreviewBrush => IsColorValid ? Brush.Parse(Color) : _item.ColorBrush;

    public bool UseDarkIcon => IsColorValid ? ListPalette.PrefersDarkIcon(Color) : _item.UseDarkIcon;

    public LucideIconKind PreviewIcon => IconKinds.Parse(Icon);

    public string DeleteQuestion => Strings.Format(nameof(Strings.DeleteConfirmQuestion), _item.TaskCount);

    [RelayCommand]
    private void SelectColor(string hex) => Color = hex;

    [RelayCommand]
    private void SelectIcon(string name) => Icon = name;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        await _service.UpdateAsync(_item.Id, Name, Color.ToUpperInvariant(), Icon, CancellationToken.None);
        await _reload(_item.Id);
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (_item.TaskCount > 0)
        {
            IsConfirmingDelete = true;
            return;
        }

        await ConfirmDeleteAsync();
    }

    [RelayCommand]
    private async Task ConfirmDeleteAsync()
    {
        await _service.DeleteAsync(_item.Id, CancellationToken.None);
        await _reload(null);
    }

    [RelayCommand]
    private void CancelDelete() => IsConfirmingDelete = false;

    private bool CanSave() => !string.IsNullOrWhiteSpace(Name) && IsColorValid && (ListPalette.IsValidIcon(Icon) || Icon == _item.Icon);
}
