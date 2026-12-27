using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Sync;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Sync;

/// <summary>Eine Zeile der Liste "Nicht abgeglichen": Feld und Grund, dazu "Erneut senden" und "Verwerfen".</summary>
public sealed class UnsyncedItemViewModel
{
    public UnsyncedItemViewModel(SyncRejection rejection, Func<SyncRejection, Task> retry, Func<SyncRejection, Task> discard)
    {
        Text = Strings.Format(nameof(Strings.SyncUnsyncedItem), SyncTexts.Field(rejection.Kind, rejection.Field), SyncTexts.Reason(rejection.Reason));
        RetryCommand = new AsyncRelayCommand(() => retry(rejection));
        DiscardCommand = new AsyncRelayCommand(() => discard(rejection));
    }

    public string Text { get; }

    public IAsyncRelayCommand RetryCommand { get; }

    public IAsyncRelayCommand DiscardCommand { get; }
}
