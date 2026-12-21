namespace Huskety.App.ViewModels.Tasks;

/// <summary>Ausgang von <see cref="TasksViewModel.ShowAsync"/>.</summary>
public enum ShowResult
{
    /// <summary>Die Liste wird angezeigt.</summary>
    Shown,

    /// <summary>Das Speichern offener Notizen scheiterte; die alte Liste bleibt stehen.</summary>
    FlushFailed,

    /// <summary>Eine neuere Anfrage hat diese abgeloest; sie bestimmt den Stand.</summary>
    Superseded,
}
