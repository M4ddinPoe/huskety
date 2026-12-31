using System.Globalization;
using Huskety.Server.Api.Resources;
using Huskety.Server.Application.Status;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Huskety.Server.Api.Pages.Admin;

/// <summary>Zustand des Servers (US-703): nur Zahlen, keine Inhalte der Konten.</summary>
public sealed class StatusModel(IServerStatusUseCase status, IStringLocalizer<AdminStrings> text) : PageModel
{
    private const double _bytesPerMegabyte = 1024d * 1024d;

    public ServerStatus Status { get; private set; } = new(string.Empty, 0, 0, 0, null);

    public string DatabaseSize =>
        string.Format(CultureInfo.CurrentCulture, text["StatusDatabaseSizeValue"].Value, Status.DatabaseSizeBytes / _bytesPerMegabyte);

    public string Maintenance => Status.LastMaintenance switch
    {
        null => text["StatusMaintenanceNever"],
        { Succeeded: true } run => string.Format(CultureInfo.CurrentCulture, text["StatusMaintenanceSucceeded"].Value, TimeOf(run)),
        var run => string.Format(CultureInfo.CurrentCulture, text["StatusMaintenanceFailed"].Value, TimeOf(run), run.ErrorKind),
    };

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Status = await status.GetAsync(cancellationToken);

    private static string TimeOf(MaintenanceRun run) =>
        run.FinishedAt.ToUniversalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}
