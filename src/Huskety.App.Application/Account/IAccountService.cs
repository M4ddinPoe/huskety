namespace Huskety.App.Application.Account;

/// <summary>Anmeldung am optionalen Server. Die App funktioniert auch ohne Konto und ohne Netz.</summary>
public interface IAccountService
{
    AccountState State { get; }

    string? ServerAddress { get; }

    string? UserName { get; }

    /// <summary>Das Token liegt nur in einer Datei, weil der System-Speicher fehlt; die Oberflaeche weist darauf hin.</summary>
    bool IsFileFallback { get; }

    /// <summary>Liest einmal den Token-Speicher und loest <see cref="StateChanged"/> aus. Danach ist <see cref="State"/> ohne Ein-/Ausgabe verfuegbar.</summary>
    Task InitializeAsync(CancellationToken cancellationToken);

    /// <summary>Wird ausgeloest, wenn sich <see cref="State"/> aendert.</summary>
    event EventHandler? StateChanged;

    Task<SignInResult> SignInAsync(SignInRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Widerruft das Token beim Server und entfernt es vom Geraet; ohne Netz wird es nur lokal entfernt. Die lokalen Daten
    /// loescht erst <see cref="ISignOutService.SignOutAsync"/>, das die Oberflaeche zum Abmelden verwendet.
    /// </summary>
    Task SignOutAsync(CancellationToken cancellationToken);

    Task<AccountActionResult> ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken cancellationToken);

    Task<DeviceList> ListDevicesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Meldet ein anderes Geraet ab. Das eigene Geraet abzumelden wirkt wie <see cref="SignOutAsync"/>; die Oberflaeche nutzt
    /// dafuer <see cref="ISignOutService.SignOutAsync"/>, damit auch die lokalen Daten geloescht werden.
    /// </summary>
    Task<AccountActionResult> EndDeviceAsync(DeviceDto device, CancellationToken cancellationToken);

    Task<AccessTokenList> ListAccessTokensAsync(CancellationToken cancellationToken);

    /// <summary>Erstellt ein Zugriffstoken. <paramref name="expiresAt"/> <c>null</c> bedeutet ohne Ablauf.</summary>
    Task<NewAccessToken> CreateAccessTokenAsync(string name, bool canWrite, DateTimeOffset? expiresAt, CancellationToken cancellationToken);

    /// <summary>Widerruft ein Zugriffstoken; der Server lehnt es danach sofort ab.</summary>
    Task<AccountActionResult> RevokeAccessTokenAsync(Guid id, CancellationToken cancellationToken);
}
