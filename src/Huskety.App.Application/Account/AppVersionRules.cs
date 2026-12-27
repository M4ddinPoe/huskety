namespace Huskety.App.Application.Account;

/// <summary>Versionsvergleich nach Major.Minor.Patch; Zusaetze wie "-beta" oder "+build" werden ignoriert.</summary>
public static class AppVersionRules
{
    /// <summary>Wahr, wenn die App mindestens die vom Server verlangte Version hat. Unlesbare Versionen gelten als zu alt.</summary>
    public static bool IsSupported(string appVersion, string minAppVersion) =>
        TryParse(appVersion, out var app) && TryParse(minAppVersion, out var minimum) && app >= minimum;

    public static bool TryParse(string? text, out Version version)
    {
        version = new Version(0, 0, 0);
        var core = text?.Split('-', '+')[0].Trim() ?? string.Empty;
        if (!Version.TryParse(core, out var parsed))
        {
            return false;
        }

        version = new Version(Math.Max(parsed.Major, 0), Math.Max(parsed.Minor, 0), Math.Max(parsed.Build, 0));
        return true;
    }
}
