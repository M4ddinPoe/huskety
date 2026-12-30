using Huskety.Server.Api.Resources;
using Huskety.Server.Application.Ai;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Huskety.Server.Api.Pages.Admin;

/// <summary>KI-Anbieter fuer alle Konten (US-601a). Der Schluessel wird nie angezeigt, nur ersetzt oder geloescht.</summary>
public sealed class AiModel(IAiAdminUseCase ai, IStringLocalizer<AdminStrings> text) : PageModel
{
    public AiAdminView Settings { get; private set; } = new(string.Empty, null, HasKey: false, AllowOwnProviders: true);

    public string? Notice { get; private set; }

    public bool NoticeIsError { get; private set; }

    /// <summary>Problem-Type des fehlgeschlagenen Verbindungstests, wie ihn auch die API liefern wuerde.</summary>
    public string? NoticeProblem { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Settings = await ai.GetAsync(cancellationToken);

    public async Task<IActionResult> OnPostSaveAsync(
        string? baseUrl, string? model, string? newKey, bool allowOwnProviders, CancellationToken cancellationToken)
    {
        var outcome = await ai.SaveAsync(new AiAdminInput(baseUrl, model, allowOwnProviders), newKey, cancellationToken);
        Settings = await ai.GetAsync(cancellationToken);
        if (outcome != AiSaveOutcome.Saved)
        {
            // Eingaben stehen bleiben lassen, den Schluessel aber nie zurueck ins Formular schreiben.
            Settings = Settings with { BaseUrl = baseUrl ?? string.Empty, Model = model, AllowOwnProviders = allowOwnProviders };
        }

        Show(text["AiSave_" + outcome], isError: outcome != AiSaveOutcome.Saved, problem: null);
        return Page();
    }

    public async Task<IActionResult> OnPostRemoveKeyAsync(CancellationToken cancellationToken)
    {
        await ai.RemoveKeyAsync(cancellationToken);
        Settings = await ai.GetAsync(cancellationToken);
        Show(text["AiKeyRemoved"], isError: false, problem: null);
        return Page();
    }

    public async Task<IActionResult> OnPostTestAsync(CancellationToken cancellationToken)
    {
        var result = await ai.TestAsync(cancellationToken);
        Settings = await ai.GetAsync(cancellationToken);
        var problem = AiProblems.TypeOf(result);
        Show(text["AiTest_" + result], isError: problem is not null, problem);
        return Page();
    }

    private void Show(string notice, bool isError, string? problem)
    {
        Notice = notice;
        NoticeIsError = isError;
        NoticeProblem = problem;
    }
}
