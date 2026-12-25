namespace Huskety.Contracts;

/// <summary>Adressen der REST-API, von App und Server gemeinsam genutzt.</summary>
public static class ApiRoutes
{
    public const string Base = "/api/v1";

    public const string Status = Base + "/status";

    public const string SetupStatus = Base + "/setup/status";

    public const string Setup = Base + "/setup";

    public const string Login = Base + "/auth/login";

    public const string ChangePassword = Base + "/auth/change-password";

    public const string Me = Base + "/auth/me";
}
