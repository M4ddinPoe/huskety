using Huskety.Domain.Accounts;
using Huskety.Server.Api.Resources;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Accounts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Huskety.Server.Api.Pages.Admin;

public sealed class IndexModel(IAccountAdminUseCase accounts, IStringLocalizer<AdminStrings> text) : PageModel
{
    public IReadOnlyList<AccountSummary> Accounts { get; private set; } = [];

    public Guid CurrentUserId => User.UserId() ?? Guid.Empty;

    public string? Message { get; private set; }

    /// <summary>Einmal-Passwort, nur in der Antwort auf Anlegen oder Zuruecksetzen. Nie gespeichert, nie im Log.</summary>
    public string? OneTimePassword { get; private set; }

    public string? OneTimePasswordFor { get; private set; }

    public Task OnGetAsync(CancellationToken cancellationToken) => LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostCreateAsync(string? newUserName, CancellationToken cancellationToken)
    {
        var name = newUserName?.Trim() ?? string.Empty;
        return await ShowAsync(await accounts.CreateAsync(name, cancellationToken), name, cancellationToken);
    }

    public async Task<IActionResult> OnPostResetAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await accounts.ResetPasswordAsync(id, cancellationToken);
        return await ShowAsync(result, await NameOfAsync(id, cancellationToken), cancellationToken);
    }

    public async Task<IActionResult> OnPostLockAsync(Guid id, CancellationToken cancellationToken) =>
        await ShowAsync(new AccountResult(await accounts.LockAsync(CurrentUserId, id, cancellationToken)), null, cancellationToken);

    public async Task<IActionResult> OnPostUnlockAsync(Guid id, CancellationToken cancellationToken) =>
        await ShowAsync(new AccountResult(await accounts.UnlockAsync(id, cancellationToken)), null, cancellationToken);

    public async Task<IActionResult> OnPostRoleAsync(Guid id, UserRole role, CancellationToken cancellationToken)
    {
        var outcome = await accounts.SetRoleAsync(CurrentUserId, id, role, cancellationToken);
        return await ShowAsync(new AccountResult(outcome), null, cancellationToken);
    }

    private async Task<IActionResult> ShowAsync(AccountResult result, string? userName, CancellationToken cancellationToken)
    {
        Message = text["Outcome_" + result.Outcome];
        OneTimePassword = result.OneTimePassword;
        OneTimePasswordFor = userName;
        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task<string> NameOfAsync(Guid id, CancellationToken cancellationToken) =>
        (await accounts.ListAsync(cancellationToken)).FirstOrDefault(account => account.Id == id)?.UserName ?? string.Empty;

    private async Task LoadAsync(CancellationToken cancellationToken) =>
        Accounts = await accounts.ListAsync(cancellationToken);
}
