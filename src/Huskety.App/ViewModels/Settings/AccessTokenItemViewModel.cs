using System.Globalization;
using Huskety.App.Application.Account;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Settings;

/// <summary>Eine Zeile der Liste "Zugriffstokens": Name, Recht, Erstellung, letzte Nutzung und Ablauf.</summary>
public sealed class AccessTokenItemViewModel(AccessTokenDto token)
{
    public AccessTokenDto Token { get; } = token;

    public string Name { get; } = token.Name;

    public string Detail { get; } = Strings.Format(
        nameof(Strings.AccessTokenDetail),
        token.CanWrite ? Strings.AccessTokenReadWrite : Strings.AccessTokenReadOnly,
        Format(token.CreatedAt),
        token.LastUsedAt is { } used ? Format(used) : Strings.AccessTokenNeverUsed,
        token.ExpiresAt is { } expires ? Format(expires) : Strings.AccessTokenNoExpiry);

    private static string Format(DateTimeOffset value) =>
        value.LocalDateTime.ToString("g", CultureInfo.CurrentCulture);
}
