using Huskety.Server.Api.Resources;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Huskety.Server.Api.Pages.Admin;

public sealed class LoginModel(IAuthenticationUseCase authentication, IStringLocalizer<AdminStrings> text) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public bool Changed { get; set; }

    public string? Error { get; private set; }

    public async Task<IActionResult> OnPostAsync(string? userName, string? password, CancellationToken cancellationToken)
    {
        var outcome = await authentication.SignInAdminAsync(userName ?? string.Empty, password ?? string.Empty, cancellationToken);
        if (outcome.Identity is not { } identity)
        {
            // Falsches Passwort, gesperrtes Konto und fehlende Admin-Rolle sehen gleich aus.
            Error = outcome.RetryAfter is null ? text["LoginFailed"] : text["LoginTooManyAttempts"];
            return Page();
        }

        await HttpContext.SignInAsync(AdminCookie.Scheme, AccountClaims.ToPrincipal(identity, AdminCookie.Scheme));
        return identity.MustChangePassword ? RedirectToPage("ChangePassword") : RedirectToPage("Index");
    }
}
