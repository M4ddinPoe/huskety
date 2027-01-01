using System.Globalization;
using System.Resources;

namespace Huskety.App.Resources;

/// <summary>Zugriff auf die Texte der Oberflaeche (Sprachen siehe <see cref="LanguageCatalog"/>, je nach Systemsprache oder Wahl).</summary>
public static class Strings
{
    private static readonly ResourceManager _manager = new("Huskety.App.Resources.Strings", typeof(Strings).Assembly);

    public static string AppTitle => Get(nameof(AppTitle));

    public static string EmptyStateText => Get(nameof(EmptyStateText));

    public static string ListsTitle => Get(nameof(ListsTitle));

    public static string ListsEmpty => Get(nameof(ListsEmpty));

    public static string NewListPlaceholder => Get(nameof(NewListPlaceholder));

    public static string AddList => Get(nameof(AddList));

    public static string MoveUp => Get(nameof(MoveUp));

    public static string MoveDown => Get(nameof(MoveDown));

    public static string NoListSelected => Get(nameof(NoListSelected));

    public static string Back => Get(nameof(Back));

    public static string EditorName => Get(nameof(EditorName));

    public static string EditorColor => Get(nameof(EditorColor));

    public static string EditorColorHex => Get(nameof(EditorColorHex));

    public static string EditorIcon => Get(nameof(EditorIcon));

    public static string InvalidColor => Get(nameof(InvalidColor));

    public static string Save => Get(nameof(Save));

    public static string DeleteList => Get(nameof(DeleteList));

    public static string DeleteConfirmQuestion => Get(nameof(DeleteConfirmQuestion));

    public static string DeleteConfirmButton => Get(nameof(DeleteConfirmButton));

    public static string Cancel => Get(nameof(Cancel));

    public static string DragHint => Get(nameof(DragHint));

    public static string NoFolder => Get(nameof(NoFolder));

    public static string EditorFolder => Get(nameof(EditorFolder));

    public static string NewFolderPlaceholder => Get(nameof(NewFolderPlaceholder));

    public static string AddFolder => Get(nameof(AddFolder));

    public static string ToggleFolder => Get(nameof(ToggleFolder));

    public static string RenameFolder => Get(nameof(RenameFolder));

    public static string DeleteFolder => Get(nameof(DeleteFolder));

    public static string ConfirmRename => Get(nameof(ConfirmRename));

    public static string ToggleTask => Get(nameof(ToggleTask));

    public static string RenameTask => Get(nameof(RenameTask));

    public static string DeleteTask => Get(nameof(DeleteTask));

    public static string TasksEmpty => Get(nameof(TasksEmpty));

    public static string TasksLoadFailed => Get(nameof(TasksLoadFailed));

    public static string TaskSaveFailed => Get(nameof(TaskSaveFailed));

    public static string NewTaskPlaceholder => Get(nameof(NewTaskPlaceholder));

    public static string AddTask => Get(nameof(AddTask));

    public static string ListSettings => Get(nameof(ListSettings));

    public static string Inbox => Get(nameof(Inbox));

    public static string MoveTask => Get(nameof(MoveTask));

    public static string NotePlaceholder => Get(nameof(NotePlaceholder));

    public static string NoteEdit => Get(nameof(NoteEdit));

    public static string NoteSaveFailed => Get(nameof(NoteSaveFailed));

    public static string NoteLoadFailed => Get(nameof(NoteLoadFailed));

    public static string DueDate => Get(nameof(DueDate));

    public static string DueTime => Get(nameof(DueTime));

    public static string DueClear => Get(nameof(DueClear));

    public static string DueSaveFailed => Get(nameof(DueSaveFailed));

    public static string ReminderTitle => Get(nameof(ReminderTitle));

    public static string ReminderBefore => Get(nameof(ReminderBefore));

    public static string ReminderFixed => Get(nameof(ReminderFixed));

    public static string ReminderClear => Get(nameof(ReminderClear));

    public static string ReminderNone => Get(nameof(ReminderNone));

    public static string ReminderAtDue => Get(nameof(ReminderAtDue));

    public static string ReminderHourBefore => Get(nameof(ReminderHourBefore));

    public static string ReminderDayBefore => Get(nameof(ReminderDayBefore));

    public static string ReminderMinutesBefore => Get(nameof(ReminderMinutesBefore));

    public static string ReminderSaveFailed => Get(nameof(ReminderSaveFailed));

    public static string ReminderLoadFailed => Get(nameof(ReminderLoadFailed));

    public static string ReminderChannelName => Get(nameof(ReminderChannelName));

    public static string ReminderChannelDescription => Get(nameof(ReminderChannelDescription));

    public static string ReminderNotificationDone => Get(nameof(ReminderNotificationDone));

    public static string ReminderBannerLabel => Get(nameof(ReminderBannerLabel));

    public static string ReminderBannerOpen => Get(nameof(ReminderBannerOpen));

    public static string ReminderBannerClose => Get(nameof(ReminderBannerClose));

    public static string MissedRemindersOne => Get(nameof(MissedRemindersOne));

    public static string MissedRemindersMany => Get(nameof(MissedRemindersMany));

    public static string MissedRemindersShow => Get(nameof(MissedRemindersShow));

    public static string MissedRemindersTitle => Get(nameof(MissedRemindersTitle));

    public static string DateHintDue => Get(nameof(DateHintDue));

    public static string DateHintDueTime => Get(nameof(DateHintDueTime));

    public static string DateHintDismiss => Get(nameof(DateHintDismiss));

    public static string TodayTitle => Get(nameof(TodayTitle));

    public static string TodayEmpty => Get(nameof(TodayEmpty));

    public static string TodayLoadFailed => Get(nameof(TodayLoadFailed));

    public static string YourLists => Get(nameof(YourLists));

    public static string TaskCountOne => Get(nameof(TaskCountOne));

    public static string TaskCountMany => Get(nameof(TaskCountMany));

    public static string DayToday => Get(nameof(DayToday));

    public static string DayYesterday => Get(nameof(DayYesterday));

    public static string DayTomorrow => Get(nameof(DayTomorrow));

    public static string YesterdayInline => Get(nameof(YesterdayInline));

    public static string OverdueShort => Get(nameof(OverdueShort));

    public static string OverdueLong => Get(nameof(OverdueLong));

    public static string NotSet => Get(nameof(NotSet));

    public static string CreatedOn => Get(nameof(CreatedOn));

    public static string DetailDue => Get(nameof(DetailDue));

    public static string DetailList => Get(nameof(DetailList));

    public static string NoteTitle => Get(nameof(NoteTitle));

    public static string CloseDetails => Get(nameof(CloseDetails));

    public static string FolderMenu => Get(nameof(FolderMenu));

    public static string AddListOrFolder => Get(nameof(AddListOrFolder));

    public static string ListOrder => Get(nameof(ListOrder));
    public static string SortToggle => Get(nameof(SortToggle));

    public static string SortManual => Get(nameof(SortManual));

    public static string SortByDate => Get(nameof(SortByDate));

    public static string SortSaveFailed => Get(nameof(SortSaveFailed));

    public static string CompletedTitle => Get(nameof(CompletedTitle));

    public static string CompletedToggle => Get(nameof(CompletedToggle));

    public static string CompletedSaveFailed => Get(nameof(CompletedSaveFailed));

    public static string TrashTitle => Get(nameof(TrashTitle));

    public static string TrashTasksSection => Get(nameof(TrashTasksSection));

    public static string TrashListsSection => Get(nameof(TrashListsSection));

    public static string TrashEmpty => Get(nameof(TrashEmpty));

    public static string TrashLoadFailed => Get(nameof(TrashLoadFailed));

    public static string TrashActionFailed => Get(nameof(TrashActionFailed));

    public static string TrashRestore => Get(nameof(TrashRestore));

    public static string TrashDeleteForever => Get(nameof(TrashDeleteForever));

    public static string TrashEmptyAction => Get(nameof(TrashEmptyAction));

    public static string TrashConfirmEmpty => Get(nameof(TrashConfirmEmpty));

    public static string TrashConfirmDelete => Get(nameof(TrashConfirmDelete));

    public static string TrashConfirmButton => Get(nameof(TrashConfirmButton));

    public static string TrashDeletedOn => Get(nameof(TrashDeletedOn));

    public static string TrashListTaskCount => Get(nameof(TrashListTaskCount));

    public static string SettingsTitle => Get(nameof(SettingsTitle));

    public static string SettingsOpen => Get(nameof(SettingsOpen));

    public static string SettingsLanguage => Get(nameof(SettingsLanguage));

    public static string LanguageSystem => Get(nameof(LanguageSystem));

    public static string SettingsTheme => Get(nameof(SettingsTheme));

    public static string ThemeSystem => Get(nameof(ThemeSystem));

    public static string ThemeLight => Get(nameof(ThemeLight));

    public static string ThemeDark => Get(nameof(ThemeDark));

    public static string SettingsShortcuts => Get(nameof(SettingsShortcuts));

    public static string InexactAlarmsTitle => Get(nameof(InexactAlarmsTitle));

    public static string InexactAlarmsDetail => Get(nameof(InexactAlarmsDetail));

    public static string AccountTitle => Get(nameof(AccountTitle));

    public static string AccountLocalMode => Get(nameof(AccountLocalMode));

    public static string AccountServer => Get(nameof(AccountServer));

    public static string AccountUserName => Get(nameof(AccountUserName));

    public static string AccountPassword => Get(nameof(AccountPassword));

    public static string AccountDeviceName => Get(nameof(AccountDeviceName));

    public static string AccountSignIn => Get(nameof(AccountSignIn));

    public static string AccountSignOut => Get(nameof(AccountSignOut));

    public static string AccountSignedInAs => Get(nameof(AccountSignedInAs));

    public static string AccountConfirmHttp => Get(nameof(AccountConfirmHttp));

    public static string AccountConfirmHttpButton => Get(nameof(AccountConfirmHttpButton));

    public static string AccountFileFallback => Get(nameof(AccountFileFallback));

    public static string AccountErrorAddress => Get(nameof(AccountErrorAddress));

    public static string AccountErrorInsecure => Get(nameof(AccountErrorInsecure));

    public static string AccountErrorUnreachable => Get(nameof(AccountErrorUnreachable));

    public static string AccountErrorAppTooOld => Get(nameof(AccountErrorAppTooOld));

    public static string AccountErrorCredentials => Get(nameof(AccountErrorCredentials));

    public static string AccountErrorLocked => Get(nameof(AccountErrorLocked));

    public static string AccountErrorFailed => Get(nameof(AccountErrorFailed));

    public static string AccountPasswordChangeRequired => Get(nameof(AccountPasswordChangeRequired));

    public static string AccountChangePassword => Get(nameof(AccountChangePassword));

    public static string AccountCurrentPassword => Get(nameof(AccountCurrentPassword));

    public static string AccountNewPassword => Get(nameof(AccountNewPassword));

    public static string AccountPasswordChanged => Get(nameof(AccountPasswordChanged));

    public static string AccountPasswordRejected => Get(nameof(AccountPasswordRejected));

    public static string AccountDevices => Get(nameof(AccountDevices));

    public static string AccountThisDevice => Get(nameof(AccountThisDevice));

    public static string AccountLastUsed => Get(nameof(AccountLastUsed));

    public static string AccountSignOutDevice => Get(nameof(AccountSignOutDevice));

    public static string AccountOffline => Get(nameof(AccountOffline));

    public static string AccountActionFailed => Get(nameof(AccountActionFailed));

    public static string AccessTokensTitle => Get(nameof(AccessTokensTitle));

    public static string AccessTokensEmpty => Get(nameof(AccessTokensEmpty));

    public static string AccessTokenName => Get(nameof(AccessTokenName));

    public static string AccessTokenReadOnlyOption => Get(nameof(AccessTokenReadOnlyOption));

    public static string AccessTokenExpiry => Get(nameof(AccessTokenExpiry));

    public static string AccessTokenCreate => Get(nameof(AccessTokenCreate));

    public static string AccessTokenShownOnce => Get(nameof(AccessTokenShownOnce));

    public static string AccessTokenDismiss => Get(nameof(AccessTokenDismiss));

    public static string AccessTokenRevoke => Get(nameof(AccessTokenRevoke));

    public static string AccessTokenReadOnly => Get(nameof(AccessTokenReadOnly));

    public static string AccessTokenReadWrite => Get(nameof(AccessTokenReadWrite));

    public static string AccessTokenNeverUsed => Get(nameof(AccessTokenNeverUsed));

    public static string AccessTokenNoExpiry => Get(nameof(AccessTokenNoExpiry));

    public static string AccessTokenDetail => Get(nameof(AccessTokenDetail));

    public static string AccessTokenRejected => Get(nameof(AccessTokenRejected));

    public static string SessionExpiredTitle => Get(nameof(SessionExpiredTitle));

    public static string SessionExpiredDetail => Get(nameof(SessionExpiredDetail));

    public static string Format(string name, params object[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, Get(name), arguments);

    public static string SyncStateSynced => Get(nameof(SyncStateSynced));

    public static string SyncStatePending => Get(nameof(SyncStatePending));

    public static string SyncStateError => Get(nameof(SyncStateError));

    public static string SyncStateSyncing => Get(nameof(SyncStateSyncing));

    public static string SyncLastSync => Get(nameof(SyncLastSync));

    public static string SyncNever => Get(nameof(SyncNever));

    public static string SyncAgoNow => Get(nameof(SyncAgoNow));

    public static string SyncAgoMinutes => Get(nameof(SyncAgoMinutes));

    public static string SyncAgoHours => Get(nameof(SyncAgoHours));

    public static string SyncAgoDays => Get(nameof(SyncAgoDays));

    public static string SyncLastFormat => Get(nameof(SyncLastFormat));

    public static string SyncErrorNetwork => Get(nameof(SyncErrorNetwork));

    public static string SyncErrorSession => Get(nameof(SyncErrorSession));

    public static string SyncErrorServer => Get(nameof(SyncErrorServer));

    public static string SyncNow => Get(nameof(SyncNow));

    public static string SyncRejectedTitle => Get(nameof(SyncRejectedTitle));

    public static string SyncRejectedDetail => Get(nameof(SyncRejectedDetail));

    public static string SyncRejectedMore => Get(nameof(SyncRejectedMore));

    public static string SyncUnsyncedTitle => Get(nameof(SyncUnsyncedTitle));

    public static string SyncUnsyncedHint => Get(nameof(SyncUnsyncedHint));

    public static string SyncUnsyncedItem => Get(nameof(SyncUnsyncedItem));

    public static string SyncRetry => Get(nameof(SyncRetry));

    public static string SyncDiscard => Get(nameof(SyncDiscard));

    public static string SyncActionFailed => Get(nameof(SyncActionFailed));

    public static string SyncReasonInvalid => Get(nameof(SyncReasonInvalid));

    public static string SyncReasonGone => Get(nameof(SyncReasonGone));

    public static string SyncReasonOther => Get(nameof(SyncReasonOther));

    public static string SyncDismiss => Get(nameof(SyncDismiss));

    public static string SyncFieldName => Get(nameof(SyncFieldName));

    public static string SyncFieldTitle => Get(nameof(SyncFieldTitle));

    public static string SyncFieldNote => Get(nameof(SyncFieldNote));

    public static string SyncFieldList => Get(nameof(SyncFieldList));

    public static string SyncFieldDue => Get(nameof(SyncFieldDue));

    public static string SyncFieldReminder => Get(nameof(SyncFieldReminder));

    public static string SyncFieldCompleted => Get(nameof(SyncFieldCompleted));

    public static string SyncFieldOrder => Get(nameof(SyncFieldOrder));

    public static string SyncFieldAppearance => Get(nameof(SyncFieldAppearance));

    public static string SyncFieldFolder => Get(nameof(SyncFieldFolder));

    public static string SyncFieldSort => Get(nameof(SyncFieldSort));

    public static string SyncFieldTrash => Get(nameof(SyncFieldTrash));

    public static string NoteVersionHintOne => Get(nameof(NoteVersionHintOne));

    public static string NoteVersionHintMany => Get(nameof(NoteVersionHintMany));

    public static string NoteVersionShow => Get(nameof(NoteVersionShow));

    public static string NoteVersionsTitle => Get(nameof(NoteVersionsTitle));

    public static string NoteVersionsCurrent => Get(nameof(NoteVersionsCurrent));

    public static string NoteVersionsRestore => Get(nameof(NoteVersionsRestore));

    public static string NoteVersionsClose => Get(nameof(NoteVersionsClose));

    public static string NoteVersionsLoading => Get(nameof(NoteVersionsLoading));

    public static string NoteVersionsOffline => Get(nameof(NoteVersionsOffline));

    public static string NoteVersionsGone => Get(nameof(NoteVersionsGone));

    public static string NoteVersionsFailed => Get(nameof(NoteVersionsFailed));

    public static string NoteVersionsEmpty => Get(nameof(NoteVersionsEmpty));

    public static string NoteVersionUnknownDevice => Get(nameof(NoteVersionUnknownDevice));

    public static string NoteVersionEmpty => Get(nameof(NoteVersionEmpty));

    public static string LocalDataTitle => Get(nameof(LocalDataTitle));

    public static string LocalDataOne => Get(nameof(LocalDataOne));

    public static string LocalDataMany => Get(nameof(LocalDataMany));

    public static string LocalDataAdopt => Get(nameof(LocalDataAdopt));

    public static string LocalDataDiscard => Get(nameof(LocalDataDiscard));

    public static string LocalDataConfirm => Get(nameof(LocalDataConfirm));

    public static string LocalDataConfirmButton => Get(nameof(LocalDataConfirmButton));

    public static string AccountSignOutUnsentTitle => Get(nameof(AccountSignOutUnsentTitle));

    public static string AccountSignOutUnsentOne => Get(nameof(AccountSignOutUnsentOne));

    public static string AccountSignOutUnsentMany => Get(nameof(AccountSignOutUnsentMany));

    public static string AccountSignOutConfirmButton => Get(nameof(AccountSignOutConfirmButton));

    public static string NtfyTitle => Get(nameof(NtfyTitle));

    public static string NtfyIntro => Get(nameof(NtfyIntro));

    public static string NtfyDoubleHint => Get(nameof(NtfyDoubleHint));

    public static string BackgroundSyncHint => Get(nameof(BackgroundSyncHint));

    public static string NtfyServer => Get(nameof(NtfyServer));

    public static string NtfyServerPlaceholder => Get(nameof(NtfyServerPlaceholder));

    public static string NtfyServerDefault => Get(nameof(NtfyServerDefault));

    public static string NtfyTopic => Get(nameof(NtfyTopic));

    public static string NtfyToken => Get(nameof(NtfyToken));

    public static string NtfyTokenStored => Get(nameof(NtfyTokenStored));

    public static string NtfyTokenOptional => Get(nameof(NtfyTokenOptional));

    public static string NtfyRemoveToken => Get(nameof(NtfyRemoveToken));

    public static string NtfyHideTitle => Get(nameof(NtfyHideTitle));

    public static string NtfyTest => Get(nameof(NtfyTest));

    public static string NtfyDelete => Get(nameof(NtfyDelete));

    public static string NtfyLastError => Get(nameof(NtfyLastError));

    public static string NtfySaved => Get(nameof(NtfySaved));

    public static string NtfyTestSent => Get(nameof(NtfyTestSent));

    public static string NtfyTokenRemoved => Get(nameof(NtfyTokenRemoved));

    public static string NtfyDeleted => Get(nameof(NtfyDeleted));

    public static string NtfyErrorNotConfigured => Get(nameof(NtfyErrorNotConfigured));

    public static string NtfyErrorServerUrl => Get(nameof(NtfyErrorServerUrl));

    public static string NtfyErrorServerUrlRequired => Get(nameof(NtfyErrorServerUrlRequired));

    public static string NtfyErrorTopic => Get(nameof(NtfyErrorTopic));

    public static string NtfyErrorToken => Get(nameof(NtfyErrorToken));

    public static string NtfyErrorBlocked => Get(nameof(NtfyErrorBlocked));

    public static string NtfyErrorUnauthorized => Get(nameof(NtfyErrorUnauthorized));

    public static string NtfyErrorUnreachable => Get(nameof(NtfyErrorUnreachable));

    public static string PasswordReveal => Get(nameof(PasswordReveal));

    public static string AccountSignInSucceeded => Get(nameof(AccountSignInSucceeded));

    public static string AiTitle => Get(nameof(AiTitle));

    public static string AiIntro => Get(nameof(AiIntro));

    public static string AiBaseUrl => Get(nameof(AiBaseUrl));

    public static string AiBaseUrlPlaceholder => Get(nameof(AiBaseUrlPlaceholder));

    public static string AiModel => Get(nameof(AiModel));

    public static string AiModelPlaceholder => Get(nameof(AiModelPlaceholder));

    public static string AiKey => Get(nameof(AiKey));

    public static string AiKeyStored => Get(nameof(AiKeyStored));

    public static string AiKeyOptional => Get(nameof(AiKeyOptional));

    public static string AiTest => Get(nameof(AiTest));

    public static string AiDelete => Get(nameof(AiDelete));

    public static string AiSaved => Get(nameof(AiSaved));

    public static string AiTestSucceeded => Get(nameof(AiTestSucceeded));

    public static string AiDeleted => Get(nameof(AiDeleted));

    public static string AiSourceOwn => Get(nameof(AiSourceOwn));

    public static string AiSourceAdmin => Get(nameof(AiSourceAdmin));

    public static string AiSourceNone => Get(nameof(AiSourceNone));

    public static string AiErrorNotConfigured => Get(nameof(AiErrorNotConfigured));

    public static string AiErrorBaseUrl => Get(nameof(AiErrorBaseUrl));

    public static string AiErrorModel => Get(nameof(AiErrorModel));

    public static string AiErrorKey => Get(nameof(AiErrorKey));

    public static string AiErrorOwnDisabled => Get(nameof(AiErrorOwnDisabled));

    public static string AiErrorBlocked => Get(nameof(AiErrorBlocked));

    public static string AiErrorUnauthorized => Get(nameof(AiErrorUnauthorized));

    public static string AiErrorUnreachable => Get(nameof(AiErrorUnreachable));

    public static string ScanTitle => Get(nameof(ScanTitle));

    public static string ScanSubtitle => Get(nameof(ScanSubtitle));

    public static string ScanTab => Get(nameof(ScanTab));

    public static string ScanTakePhoto => Get(nameof(ScanTakePhoto));

    public static string ScanPickImage => Get(nameof(ScanPickImage));

    public static string ScanPickerTitle => Get(nameof(ScanPickerTitle));

    public static string ScanChecking => Get(nameof(ScanChecking));

    public static string ScanSending => Get(nameof(ScanSending));

    public static string ScanReviewTitle => Get(nameof(ScanReviewTitle));

    public static string ScanReviewHint => Get(nameof(ScanReviewHint));

    public static string ScanTargetList => Get(nameof(ScanTargetList));

    public static string ScanSuggestionInclude => Get(nameof(ScanSuggestionInclude));

    public static string ScanSuggestionTitle => Get(nameof(ScanSuggestionTitle));

    public static string ScanRemoveDate => Get(nameof(ScanRemoveDate));

    public static string ScanApply => Get(nameof(ScanApply));

    public static string ScanDiscard => Get(nameof(ScanDiscard));

    public static string ScanSavedOne => Get(nameof(ScanSavedOne));

    public static string ScanSavedMany => Get(nameof(ScanSavedMany));

    public static string ScanSaveFailed => Get(nameof(ScanSaveFailed));

    public static string ScanNothingFoundTitle => Get(nameof(ScanNothingFoundTitle));

    public static string ScanRescan => Get(nameof(ScanRescan));

    public static string ScanLocalMode => Get(nameof(ScanLocalMode));

    public static string ScanOffline => Get(nameof(ScanOffline));

    public static string ScanNotConfigured => Get(nameof(ScanNotConfigured));

    public static string ScanImageUnreadable => Get(nameof(ScanImageUnreadable));

    public static string ScanImageTooLarge => Get(nameof(ScanImageTooLarge));

    public static string ScanUnsupportedImage => Get(nameof(ScanUnsupportedImage));

    public static string ScanLimit => Get(nameof(ScanLimit));

    public static string ScanLimitMinutes => Get(nameof(ScanLimitMinutes));

    public static string ScanBlocked => Get(nameof(ScanBlocked));

    public static string ScanAiUnauthorized => Get(nameof(ScanAiUnauthorized));

    public static string ScanAiUnreachable => Get(nameof(ScanAiUnreachable));

    public static string ScanFailed => Get(nameof(ScanFailed));

    public static string ScanNothingFound => Get(nameof(ScanNothingFound));

    public static string ScanNoPhotoApp => Get(nameof(ScanNoPhotoApp));

    public static string ScanRetry => Get(nameof(ScanRetry));

    public static string ExportTitle => Get(nameof(ExportTitle));

    public static string ExportIntro => Get(nameof(ExportIntro));

    public static string ExportButton => Get(nameof(ExportButton));

    public static string ExportPickerTitle => Get(nameof(ExportPickerTitle));

    public static string ExportFileType => Get(nameof(ExportFileType));

    public static string ExportSaved => Get(nameof(ExportSaved));

    public static string ExportOffline => Get(nameof(ExportOffline));

    public static string ExportSessionExpired => Get(nameof(ExportSessionExpired));

    public static string ExportFailed => Get(nameof(ExportFailed));

    public static string ExportWriteFailed => Get(nameof(ExportWriteFailed));

    public static string ImportIntro => Get(nameof(ImportIntro));

    public static string ImportButton => Get(nameof(ImportButton));

    public static string ImportPickerTitle => Get(nameof(ImportPickerTitle));

    public static string ImportConfirmTitle => Get(nameof(ImportConfirmTitle));

    public static string ImportConfirmText => Get(nameof(ImportConfirmText));

    public static string ImportConfirmButton => Get(nameof(ImportConfirmButton));

    public static string ImportDone => Get(nameof(ImportDone));

    public static string ImportInvalid => Get(nameof(ImportInvalid));

    public static string ImportVersion => Get(nameof(ImportVersion));

    public static string ImportTooLarge => Get(nameof(ImportTooLarge));

    public static string ImportOffline => Get(nameof(ImportOffline));

    public static string ImportSessionExpired => Get(nameof(ImportSessionExpired));

    public static string ImportFailed => Get(nameof(ImportFailed));

    public static string ImportReadFailed => Get(nameof(ImportReadFailed));

    public static string ImportIntroLocal => Get(nameof(ImportIntroLocal));

    public static string ImportConfirmTextLocal => Get(nameof(ImportConfirmTextLocal));

    public static string ImportVersionLocal => Get(nameof(ImportVersionLocal));

    private static string Get(string name) =>
        _manager.GetString(name, CultureInfo.CurrentUICulture) ?? name;
}
