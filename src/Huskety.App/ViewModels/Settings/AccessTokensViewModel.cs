using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Settings;

/// <summary>Bereich "Zugriffstokens" in den Einstellungen: Tokens anlegen, einmalig anzeigen und widerrufen.</summary>
public sealed partial class AccessTokensViewModel(IAccountService account) : ObservableObject, IDisposable
{
    private readonly CancellationTokenSource _cancellation = new();

    [ObservableProperty]
    private string _name = string.Empty;

    /// <summary>Nur-Lesen ist vorgewaehlt; wer schreiben will, muss es bewusst abwaehlen.</summary>
    [ObservableProperty]
    private bool _readOnly = true;

    /// <summary>Letzter Tag, an dem das Token noch gilt; <c>null</c> heisst ohne Ablauf.</summary>
    [ObservableProperty]
    private DateTimeOffset? _expiryDate;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNewToken))]
    private string _newToken = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    private string _message = string.Empty;

    public ObservableCollection<AccessTokenItemViewModel> Tokens { get; } = [];

    public bool HasNewToken => NewToken.Length > 0;

    public bool HasMessage => Message.Length > 0;

    public void Dispose() => _cancellation.Cancel();

    /// <summary>Laedt die Liste neu. Fehler erscheinen als Nachricht.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var list = await account.ListAccessTokensAsync(cancellationToken);
        Tokens.Clear();
        foreach (var token in list.Tokens)
        {
            Tokens.Add(new AccessTokenItemViewModel(token));
        }

        if (list.Result != AccountActionResult.Success)
        {
            Message = MessageFor(list.Result);
        }
    }

    /// <summary>Vergisst alles, auch ein noch angezeigtes Token (Abmelden).</summary>
    public void Clear()
    {
        Tokens.Clear();
        NewToken = string.Empty;
        Message = string.Empty;
    }

    [RelayCommand]
    private Task CreateAsync() => RunAsync(async token =>
    {
        var expiresAt = ExpiryDate is { } day ? new DateTimeOffset(day.Date.AddDays(1), day.Offset) : (DateTimeOffset?)null;
        var created = await account.CreateAccessTokenAsync(Name, !ReadOnly, expiresAt, token);
        if (created.Result != AccountActionResult.Success)
        {
            Message = MessageFor(created.Result);
            return;
        }

        NewToken = created.Token ?? string.Empty;
        Message = string.Empty;
        Name = string.Empty;
        ExpiryDate = null;
        ReadOnly = true;
        await LoadAsync(token);
    });

    [RelayCommand]
    private Task RevokeAsync(AccessTokenItemViewModel item) => RunAsync(async token =>
    {
        var result = await account.RevokeAccessTokenAsync(item.Token.Id, token);
        Message = result == AccountActionResult.Success ? string.Empty : MessageFor(result);
        await LoadAsync(token);
    });

    [RelayCommand]
    private void DismissNewToken() => NewToken = string.Empty;

    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        try
        {
            await action(_cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            // Die App wird beendet: nichts anzeigen.
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecretStoreException)
        {
            Message = Strings.AccountActionFailed;
        }
    }

    private static string MessageFor(AccountActionResult result) => result switch
    {
        AccountActionResult.Offline => Strings.AccountOffline,
        AccountActionResult.SessionExpired => Strings.SessionExpiredTitle,
        AccountActionResult.Rejected => Strings.AccessTokenRejected,
        _ => Strings.AccountActionFailed,
    };
}
