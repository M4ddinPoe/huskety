using System.Globalization;
using Huskety.App.Application.Sync;
using Huskety.App.Resources;
using Huskety.Contracts;

namespace Huskety.App.ViewModels.Sync;

/// <summary>Texte zum Abgleich. Fehlertexte des Servers werden nie angezeigt, nur die uebersetzten Gruende.</summary>
internal static class SyncTexts
{
    public static string State(SyncState state, bool syncing)
    {
        if (syncing)
        {
            return Strings.SyncStateSyncing;
        }

        return state switch
        {
            SyncState.Pending => Strings.SyncStatePending,
            SyncState.Error => Strings.SyncStateError,
            _ => Strings.SyncStateSynced,
        };
    }

    public static string Error(SyncErrorKind error) => error switch
    {
        SyncErrorKind.Network => Strings.SyncErrorNetwork,
        SyncErrorKind.SessionExpired => Strings.SyncErrorSession,
        SyncErrorKind.Server => Strings.SyncErrorServer,
        _ => string.Empty,
    };

    /// <summary>"vor 3 Min. · 14:02": relative und absolute Zeit; an einem anderen Tag mit Datum.</summary>
    public static string LastSync(DateTimeOffset? last, TimeProvider time)
    {
        if (last is not { } moment)
        {
            return Strings.SyncNever;
        }

        var local = TimeZoneInfo.ConvertTime(moment, time.LocalTimeZone);
        var today = time.GetLocalNow().Date == local.Date;
        var absolute = local.ToString(today ? "t" : "g", CultureInfo.CurrentCulture);
        return Strings.Format(nameof(Strings.SyncLastFormat), Ago(time.GetUtcNow() - moment), absolute);
    }

    public static string Field(string kind, string field) => field switch
    {
        "name" => Strings.SyncFieldName,
        "title" => Strings.SyncFieldTitle,
        "note" => Strings.SyncFieldNote,
        "listId" => Strings.SyncFieldList,
        "dueDate" or "dueTime" => Strings.SyncFieldDue,
        "reminderAt" => Strings.SyncFieldReminder,
        "completed" => Strings.SyncFieldCompleted,
        "sortOrder" => Strings.SyncFieldOrder,
        "color" or "icon" => Strings.SyncFieldAppearance,
        "folderId" => Strings.SyncFieldFolder,
        "sortMode" => Strings.SyncFieldSort,
        SyncKinds.DeletedField or SyncKinds.PurgedField => Strings.SyncFieldTrash,
        _ => kind,
    };

    public static string Reason(string reason) => reason switch
    {
        "invalidValue" or "unknownField" or "unknownKind" or "validation" => Strings.SyncReasonInvalid,
        "purged" or "unknown" or "unknownReference" or "notDeleted" => Strings.SyncReasonGone,
        _ => Strings.SyncReasonOther,
    };

    private static string Ago(TimeSpan age)
    {
        if (age < TimeSpan.FromMinutes(1))
        {
            return Strings.SyncAgoNow;
        }

        if (age < TimeSpan.FromHours(1))
        {
            return Strings.Format(nameof(Strings.SyncAgoMinutes), (int)age.TotalMinutes);
        }

        return age < TimeSpan.FromDays(1)
            ? Strings.Format(nameof(Strings.SyncAgoHours), (int)age.TotalHours)
            : Strings.Format(nameof(Strings.SyncAgoDays), (int)age.TotalDays);
    }
}
