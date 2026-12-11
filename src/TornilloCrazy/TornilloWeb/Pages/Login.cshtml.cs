using DataServicio.Servicio;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Serilog;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace TornilloWeb.Pages;

[AllowAnonymous]
public class LoginModel(UsuarioService usuarioService) : PageModel
{
    private readonly Serilog.ILogger _log = Log.ForContext<LoginModel>();

    [BindProperty]
    public LoginInputModel Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public string? MensajeError { get; private set; }

    public void OnGet()
    {
        try
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                Response.Redirect("/Admin/Index");
            }

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnGet", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnGet");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            return;
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var login = Input.LoginUser.Trim();
            var password = Input.LoginPwd.Trim();
            _log.Information("Intento de inicio de sesión para {Usuario}.", login);

            var usuario = await usuarioService.AutenticarAsync(login, password);

            if (usuario is null)
            {
                _log.Warning("Inicio de sesión rechazado para {Usuario}.", login);
                MensajeError = "Usuario o contraseña inválidos.";
                return Page();
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, usuario.UsuarioId.ToString()),
                new(ClaimTypes.Name, usuario.LoginUser),
                new(ClaimTypes.Role, "Admin")
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = false,
                    AllowRefresh = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
                });

            _log.Information("Inicio de sesión correcto para {Usuario} ({UsuarioId}).", usuario.LoginUser, usuario.UsuarioId);

            if (!string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
            {
                return LocalRedirect(ReturnUrl);
            }

            return RedirectToPage("/Admin/Operacion/VentaEdit");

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

    public sealed class LoginInputModel
    {
        [Required(ErrorMessage = "El usuario es obligatorio")]
        [Display(Name = "Usuario")]
        public string LoginUser { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria")]
        [Display(Name = "Contraseña")]
        public string LoginPwd { get; set; } = string.Empty;
    }
}
