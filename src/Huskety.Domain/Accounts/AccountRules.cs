namespace Huskety.Domain.Accounts;

/// <summary>Regeln fuer Benutzernamen und Passwoerter (docs/festlegungen.md, Abschnitt Anmeldung).</summary>
public static class AccountRules
{
    public const int MinPasswordLength = 10;

    public const int MinUserNameLength = 3;

    public const int MaxUserNameLength = 32;

    /// <summary>3 bis 32 Zeichen aus a-z, 0-9, Punkt, Unterstrich und Bindestrich. Grossbuchstaben zaehlen als Kleinbuchstaben.</summary>
    public static bool IsValidUserName(string? userName)
    {
        var trimmed = userName?.Trim();
        return trimmed is { Length: >= MinUserNameLength and <= MaxUserNameLength }
            && trimmed.All(IsAllowedUserNameCharacter);
    }

    public static bool IsValidPassword(string? password) =>
        password is not null && password.Length >= MinPasswordLength;

    private static bool IsAllowedUserNameCharacter(char character) =>
        character is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '.' or '_' or '-';
}
