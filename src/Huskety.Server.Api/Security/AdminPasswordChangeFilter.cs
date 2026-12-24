using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Huskety.Server.Api.Security;

/// <summary>Schickt einen Admin mit Einmal-Passwort auf die Seite "Passwort aendern", bis er es gewechselt hat.</summary>
internal sealed class AdminPasswordChangeFilter : IAsyncPageFilter
{
    private static readonly string[] _allowedPages = ["/Admin/ChangePassword", "/Admin/Logout"];

    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;

    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        var mustChange = context.HttpContext.User.MustChangePasswordOf();
        var page = context.ActionDescriptor.ViewEnginePath;
        if (mustChange && !_allowedPages.Contains(page, StringComparer.OrdinalIgnoreCase))
        {
            context.Result = new RedirectToPageResult("/Admin/ChangePassword");
            return;
        }

        await next();
    }
}
