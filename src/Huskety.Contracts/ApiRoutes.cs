namespace Huskety.Contracts;

/// <summary>Adressen der REST-API, von App und Server gemeinsam genutzt.</summary>
public static class ApiRoutes
{
    public const string Base = "/api/v1";

    public const string Info = Base + "/info";

    public const string SetupStatus = Base + "/setup/status";

    public const string Setup = Base + "/setup";

    public const string Login = Base + "/auth/login";

    public const string Logout = Base + "/auth/logout";

    public const string ChangePassword = Base + "/auth/change-password";

    public const string Me = Base + "/auth/me";

    public const string Sessions = Base + "/auth/sessions";

    public const string SessionById = Sessions + "/{id:guid}";

    public const string AccessTokens = Base + "/auth/tokens";

    public const string AccessTokenById = AccessTokens + "/{id:guid}";

    public const string Account = Base + "/account";

    public const string AccountNtfy = Account + "/ntfy";

    public const string AccountNtfyTest = AccountNtfy + "/test";

    public const string AccountAi = Account + "/ai";

    public const string AccountAiTest = AccountAi + "/test";

    public const string Folders = Base + "/folders";

    public const string FolderById = Folders + "/{id:guid}";

    public const string FolderRestore = FolderById + "/restore";

    public const string Lists = Base + "/lists";

    public const string ListById = Lists + "/{id:guid}";

    public const string ListRestore = ListById + "/restore";

    public const string Tasks = Base + "/tasks";

    public const string TaskById = Tasks + "/{id:guid}";

    public const string TaskRestore = TaskById + "/restore";

    public const string TaskNoteVersions = TaskById + "/note-versions";

    public const string TaskNoteVersionRestore = TaskNoteVersions + "/{versionId:guid}/restore";

    public const string SyncPush = Base + "/sync/push";

    public const string SyncPull = Base + "/sync/pull";

    public const string Events = Base + "/events";

    public const string Scan = Base + "/scan";

    public const string Export = Base + "/export";

    public const string Import = Base + "/import";

    public const string OpenApi = Base + "/openapi.json";
}
