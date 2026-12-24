namespace Huskety.Domain.Accounts;

/// <summary>Regeln fuer Benutzernamen und Passwoerter (docs/festlegungen.md, Abschnitt Anmeldung).</summary>
public static class AccountRules
{
    public const int MinPasswordLength = 10;

    public const int MaxUserNameLength = 100;

    public static bool IsValidUserName(string? userName)
    {
        var trimmed = userName?.Trim();
        return !string.IsNullOrEmpty(trimmed) && trimmed.Length <= MaxUserNameLength;
    }

    public static bool IsValidPassword(string? password) =>
        password is not null && password.Length >= MinPasswordLength;
}
