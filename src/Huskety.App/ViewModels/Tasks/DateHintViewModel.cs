using System.Globalization;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Tasks;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>
/// Die Vorschau der Datumserkennung unter dem Eingabefeld. Sie erscheint schon beim Tippen und laesst sich verwerfen;
/// dann bleibt der Text unveraendert Titel, bis das Feld wieder leer ist.
/// </summary>
public sealed partial class DateHintViewModel(IDateRecognizer? recognizer) : ObservableObject
{
    private bool _dismissed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible), nameof(Summary))]
    private DateRecognition? _current;

    public bool IsVisible => Current is not null;

    public string Summary => Current switch
    {
        null => string.Empty,
        { Time: { } time } recognition => Strings.Format(
            "DateHintDueTime", recognition.Date.ToString("D", CultureInfo.CurrentCulture), time.ToString("t", CultureInfo.CurrentCulture)),
        var recognition => Strings.Format("DateHintDue", recognition.Date.ToString("D", CultureInfo.CurrentCulture)),
    };

    /// <summary>Prueft den eingetippten Text neu; ein leeres Feld hebt ein Verwerfen auf.</summary>
    public void Update(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            _dismissed = false;
        }

        Current = _dismissed || recognizer is null ? null : Recognize(recognizer, text);
    }

    private static DateRecognition? Recognize(IDateRecognizer recognizer, string text)
    {
        try
        {
            return recognizer.Recognize(text);
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    [RelayCommand]
    private void Dismiss()
    {
        _dismissed = true;
        Current = null;
    }
}
