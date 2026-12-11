using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Serilog;

namespace TornilloWeb.Pages;

[Authorize]
public class LogoutModel : PageModel
{
    private readonly Serilog.ILogger _log = Log.ForContext<LogoutModel>();
    public string? MensajeError { get; private set; }

    public async Task<IActionResult> OnPostAsync()
    {
        try
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToPage("/Login");

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            return Page();
        }
    }
}
