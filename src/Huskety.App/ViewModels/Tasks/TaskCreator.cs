using Huskety.App.Application.Reminders;
using Huskety.App.Application.Tasks;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>
/// Legt eine Aufgabe an und uebernimmt dabei eine erkannte Faelligkeit samt Erinnerung (nur mit Uhrzeit, zur Faelligkeit).
/// Scheitert das Uebernehmen, bleibt der eingetippte Text vollstaendig als Titel erhalten.
/// </summary>
internal sealed class TaskCreator(ITaskService service, IReminderService? reminders)
{
    public async Task<TaskDto> CreateAsync(Guid listId, string text, DateRecognition? recognition)
    {
        if (recognition is null)
        {
            return await service.AddAsync(listId, text, CancellationToken.None);
        }

        var task = await service.AddAsync(listId, recognition.Title, CancellationToken.None);
        try
        {
            return await ApplyAsync(task, recognition);
        }
        catch (Exception)
        {
            return await FallbackAsync(task, text);
        }
    }

    private async Task<TaskDto> ApplyAsync(TaskDto task, DateRecognition recognition)
    {
        var due = await service.SetDueAsync(task.Id, recognition.Date, recognition.Time, CancellationToken.None);
        if (recognition.Time is not null && reminders is not null)
        {
            await reminders.SetAsync(task.Id, ReminderDto.Before(0), CancellationToken.None);
        }

        return task with { DueDate = due.Date, DueTime = due.Time, IsOverdue = due.IsOverdue };
    }

    private async Task<TaskDto> FallbackAsync(TaskDto task, string text)
    {
        await TryAsync(() => service.SetDueAsync(task.Id, null, null, CancellationToken.None));
        var title = text.Trim();
        var renamed = await TryAsync(() => service.RenameAsync(task.Id, title, CancellationToken.None));
        return renamed ? task with { Title = title } : task;
    }

    private static async Task<bool> TryAsync(Func<Task> action)
    {
        try
        {
            await action();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
