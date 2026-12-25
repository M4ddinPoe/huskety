using Huskety.Server.Api.Resources;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Huskety.Server.Api.Pages.Admin;

public sealed class ChangePasswordModel(IPasswordChangeUseCase passwordChange, IStringLocalizer<AdminStrings> text) : PageModel
{
    public string? Error { get; private set; }

    public async Task<IActionResult> OnPostAsync(
        string? currentPassword,
        string? newPassword,
        string? repeatPassword,
        CancellationToken cancellationToken)
    {
        if (newPassword != repeatPassword)
        {
            Error = text["ChangeNotEqual"];
            return Page();
        }

        var outcome = await passwordChange.ChangeAsync(
            User.UserId() ?? Guid.Empty, null, currentPassword ?? string.Empty, newPassword ?? string.Empty, cancellationToken);
        if (outcome != PasswordChangeOutcome.Changed)
        {
            Error = text[outcome switch
            {
                PasswordChangeOutcome.NewPasswordInvalid => "ChangeNewInvalid",
                PasswordChangeOutcome.TooManyAttempts => "ChangeTooManyAttempts",
                _ => "ChangeCurrentWrong",
            }];
            return Page();
        }

        // Der Wechsel erneuert den Sicherheitsstempel, die bisherige Anmeldung ist damit ungueltig.
        await HttpContext.SignOutAsync(AdminCookie.Scheme);
        return RedirectToPage("Login", new { changed = true });
    }
}
