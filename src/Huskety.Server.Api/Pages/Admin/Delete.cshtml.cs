using Huskety.Server.Api.Resources;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Accounts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Huskety.Server.Api.Pages.Admin;

public sealed class DeleteModel(IAccountAdminUseCase accounts, IStringLocalizer<AdminStrings> text) : PageModel
{
    public AccountSummary? Account { get; private set; }

    public string? Error { get; private set; }

    public async Task OnGetAsync(Guid id, CancellationToken cancellationToken) =>
        Account = await FindAsync(id, cancellationToken);

    public async Task<IActionResult> OnPostAsync(Guid id, string? confirmation, CancellationToken cancellationToken)
    {
        var outcome = await accounts.DeleteAsync(User.UserId() ?? Guid.Empty, id, confirmation ?? string.Empty, cancellationToken);
        if (outcome == AccountOutcome.Done || outcome == AccountOutcome.NotFound)
        {
            return RedirectToPage("Index");
        }

        Account = await FindAsync(id, cancellationToken);
        Error = text["Outcome_" + outcome];
        return Page();
    }

    private async Task<AccountSummary?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        (await accounts.ListAsync(cancellationToken)).FirstOrDefault(account => account.Id == id);
}
