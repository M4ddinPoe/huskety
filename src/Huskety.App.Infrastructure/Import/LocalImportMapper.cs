using System.Globalization;
using Huskety.App.Infrastructure.Sync;
using Huskety.Contracts.Export;
using Huskety.Domain.Sync;
using Huskety.Domain.Todos;

namespace Huskety.App.Infrastructure.Import;

/// <summary>
/// Gegenstueck zu <c>LocalExportMapper</c>: legt Eintraege aus einer gepruften Exportdatei an, wie es die App beim Anlegen tut
/// (jedes Feld mit dem Zeitpunkt des Imports, geschrieben von diesem Geraet). Farbe und Symbol wie beim Abgleich zurueck in Hex
/// und Pascal-Namen. <c>createdAt</c>, <c>updatedAt</c> und <c>completedAt</c> der Datei werden wie beim Server nicht uebernommen.
/// </summary>
internal static class LocalImportMapper
{
    private const string _dateFormat = "yyyy-MM-dd";
    private const string _timeFormat = "HH:mm";
    private const string _reminderFormat = "yyyy-MM-dd'T'HH:mm";

    public static Folder ToFolder(ExportFolder source, DateTimeOffset now) =>
        new(source.Id, now, new(source.Name, now), new(source.SortOrder, now), new(false, now), new(false, now));

    public static TodoList ToList(ExportList source, DateTimeOffset now) => new(
        source.Id,
        now,
        new(source.Name, now),
        new(source.SortOrder, now),
        new(false, now),
        new(SyncAppearance.ColorHex(source.Color), now),
        new(SyncAppearance.IconFromName(source.Icon), now),
        new(source.FolderId, now),
        new(source.SortMode == SortModes.Due ? TaskSort.ByDate : TaskSort.Manual, now),
        new(false, now));

    /// <summary>Wie in der Domain (<see cref="TodoTask.SetDue"/>) gibt es ohne Tag keine Uhrzeit.</summary>
    public static TodoTask ToTask(ExportTask source, DateTimeOffset now)
    {
        DateOnly? date = source.DueDate is { } day ? DateOnly.ParseExact(day, _dateFormat, CultureInfo.InvariantCulture) : null;
        TimeOnly? time = date is not null && source.DueTime is { } clock
            ? TimeOnly.ParseExact(clock, _timeFormat, CultureInfo.InvariantCulture)
            : null;
        DateTime? reminder = source.ReminderAt is { } at
            ? DateTime.ParseExact(at, _reminderFormat, CultureInfo.InvariantCulture)
            : null;
        return new(
            source.Id,
            now,
            new(source.ListId, now),
            new(source.Title, now),
            new(date, now),
            new(time, now),
            new(source.Completed, now),
            new(Recurrence.None, now),
            new(source.SortOrder, now),
            new(false, now),
            new(source.Note ?? string.Empty, now),
            new(reminder, now));
    }
}
