namespace Huskety.App.Application.Account;

/// <summary>Eingaben der Anmeldung.</summary>
/// <param name="ServerAddress">Eingegebene Serveradresse.</param>
/// <param name="UserName">Benutzername.</param>
/// <param name="Password">Passwort; wird nicht gespeichert.</param>
/// <param name="DeviceName">Name dieses Geraets, nur hier aenderbar.</param>
/// <param name="ConfirmedInsecure">Der Nutzer hat HTTP an eine private Adresse bestaetigt.</param>
public sealed record SignInRequest(
    string ServerAddress, string UserName, string Password, string DeviceName, bool ConfirmedInsecure);
