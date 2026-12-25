using Huskety.App.Application.Abstractions;

namespace Huskety.App.Application.Account;

/// <summary>Regeln fuer die Serveradresse: HTTPS immer, HTTP nur an private Adressen und nach Bestaetigung.</summary>
public static class ServerAddressRules
{
    public static async Task<AddressCheck> CheckAsync(
        string? input, IHostResolver resolver, CancellationToken cancellationToken)
    {
        var text = (input ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            return new AddressCheck(null, AddressStatus.Invalid);
        }

        if (!text.Contains("://", StringComparison.Ordinal))
        {
            text = "https://" + text;
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)
            || uri.Host.Length == 0
            || uri.UserInfo.Length > 0
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            return new AddressCheck(null, AddressStatus.Invalid);
        }

        var root = new UriBuilder(uri.Scheme, uri.Host, uri.Port).Uri;
        if (uri.Scheme == Uri.UriSchemeHttps)
        {
            return new AddressCheck(root, AddressStatus.Secure);
        }

        var addresses = await resolver.ResolveAsync(uri.Host, cancellationToken);
        var allPrivate = addresses.Count > 0 && addresses.All(PrivateNetworks.IsPrivate);
        return new AddressCheck(root, allPrivate ? AddressStatus.NeedsConfirmation : AddressStatus.Rejected);
    }
}
