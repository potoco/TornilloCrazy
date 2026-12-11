using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using DataServicio.Modelo;
using DataServicio.Servicio;
using Serilog;

namespace TornilloWeb.Pages.Admin.Proveedores;

public class ProveedorCrudModel : PageModel
{
    public sealed class ProveedorForm
    {
        [Required, StringLength(19)]
        public string CUIT { get; set; } = string.Empty;

        [Required, StringLength(130)]
        public string RazonSocial { get; set; } = string.Empty;
    }

    public sealed class DireccionForm
    {
        [Required, StringLength(25)]
        public string Calle { get; set; } = string.Empty;

        [StringLength(10)]
        public string? Numero { get; set; }

        [StringLength(10)]
        public string? Piso { get; set; }

        [StringLength(10)]
        public string? Depto { get; set; }
    }

    public sealed class TelefonoForm
    {
        [Required, StringLength(20)]
        public string Telefono { get; set; } = string.Empty;
    }

    public sealed class EmailForm
    {
        [Required, StringLength(90), EmailAddress]
        public string Email { get; set; } = string.Empty;
    }

    private readonly ProveedorService _proveedorService;
    private readonly Serilog.ILogger _log = Log.ForContext<ProveedorCrudModel>();

    public ProveedorCrudModel(ProveedorService proveedorService)
    {
        _proveedorService = proveedorService;
    }

    [BindProperty(SupportsGet = true)]
    public int? ProveedorId { get; set; }

    [BindProperty]
    public ProveedorForm ProveedorInput { get; set; } = new();

    [BindProperty]
    public DireccionForm DireccionInput { get; set; } = new();

    [BindProperty]
    public TelefonoForm TelefonoInput { get; set; } = new();

    [BindProperty]
    public EmailForm EmailInput { get; set; } = new();

    public List<ProveedorDto> Proveedores { get; private set; } = [];
    public PersonaService.ProveedorPersonaDetalle? ProveedorSeleccionado { get; private set; }
    public bool EsEdicion => ProveedorSeleccionado is not null;

    [TempData]
    public string? MensajeOk { get; set; }

    [TempData]
    public string? MensajeError { get; set; }

    public async Task OnGetAsync()
    {
        try
        {
            await CargarPaginaAsync(ProveedorId);

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnGetAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnGetAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            return;
        }
    }

    public async Task<IActionResult> OnPostCrearAsync()
    {
        try
        {
            ModelState.Clear();
            if (!TryValidateModel(ProveedorInput, nameof(ProveedorInput)))
            {
                await CargarPaginaAsync(null);
                return Page();
            }

            var creado = await _proveedorService.CrearProveedorAsync(ProveedorInput.CUIT, ProveedorInput.RazonSocial);
            _log.Information("Proveedor {ProveedorId} creado desde ProveedorCrud.", creado.ProveedorId);
            MensajeOk = "Proveedor creado correctamente.";
            return RedirectToPage(new { proveedorId = creado.ProveedorId });

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostCrearAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostCrearAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProveedorId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostActualizarAsync(int proveedorId, int personaId)
    {
        try
        {
            ModelState.Clear();
            if (!TryValidateModel(ProveedorInput, nameof(ProveedorInput)))
            {
                await CargarPaginaAsync(proveedorId);
                return Page();
            }

            await _proveedorService.ActualizarDatosPersonaAsync(personaId, ProveedorInput.CUIT, ProveedorInput.RazonSocial);
            _log.Information("Proveedor {ProveedorId} actualizado desde ProveedorCrud.", proveedorId);
            MensajeOk = "Proveedor actualizado correctamente.";
            return RedirectToPage(new { proveedorId });

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostActualizarAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostActualizarAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProveedorId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostEliminarProveedorAsync(int proveedorId)
    {
        try
        {
            await _proveedorService.BajaLogicaProveedorAsync(proveedorId);
            _log.Information("Proveedor {ProveedorId} desactivado desde ProveedorCrud.", proveedorId);
            MensajeOk = "Proveedor desactivado correctamente.";
            return RedirectToPage();

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostEliminarProveedorAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostEliminarProveedorAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProveedorId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostAgregarDireccionAsync(int proveedorId, int personaId)
    {
        try
        {
            ModelState.Clear();
            if (!TryValidateModel(DireccionInput, nameof(DireccionInput)))
            {
                await CargarPaginaAsync(proveedorId);
                return Page();
            }

            await _proveedorService.AgregarDireccionAsync(personaId, DireccionInput.Calle, DireccionInput.Numero, DireccionInput.Piso, DireccionInput.Depto);
            _log.Information("Dirección agregada para la persona {PersonaId} del proveedor {ProveedorId}.", personaId, proveedorId);
            MensajeOk = "Dirección agregada correctamente.";
            return RedirectToPage(new { proveedorId });

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostAgregarDireccionAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostAgregarDireccionAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProveedorId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostActualizarDireccionAsync(int proveedorId, int personaId, int direccionId, string calle, string? numero, string? piso, string? depto)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(calle))
            {
                MensajeError = "La calle es obligatoria.";
                await CargarPaginaAsync(proveedorId);
                return Page();
            }

            await _proveedorService.ActualizarDireccionAsync(personaId, direccionId, calle, numero, piso, depto);
            _log.Information("Dirección {DireccionId} actualizada para el proveedor {ProveedorId}.", direccionId, proveedorId);
            MensajeOk = "Dirección actualizada correctamente.";
            return RedirectToPage(new { proveedorId });

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostActualizarDireccionAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostActualizarDireccionAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProveedorId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostEliminarDireccionAsync(int proveedorId, int personaId, int direccionId)
    {
        try
        {
            await _proveedorService.EliminarDireccionAsync(personaId, direccionId);
            _log.Information("Dirección {DireccionId} eliminada para el proveedor {ProveedorId}.", direccionId, proveedorId);
            MensajeOk = "Dirección eliminada correctamente.";
            return RedirectToPage(new { proveedorId });

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostEliminarDireccionAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostEliminarDireccionAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProveedorId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostAgregarTelefonoAsync(int proveedorId, int personaId)
    {
        try
        {
            ModelState.Clear();
            if (!TryValidateModel(TelefonoInput, nameof(TelefonoInput)))
            {
                await CargarPaginaAsync(proveedorId);
                return Page();
            }

            await _proveedorService.AgregarTelefonoAsync(personaId, TelefonoInput.Telefono);
            _log.Information("Teléfono agregado para el proveedor {ProveedorId}.", proveedorId);
            MensajeOk = "Teléfono agregado correctamente.";
            return RedirectToPage(new { proveedorId });

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostAgregarTelefonoAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostAgregarTelefonoAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProveedorId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostActualizarTelefonoAsync(int proveedorId, int personaId, int telefonoId, string telefono)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(telefono))
            {
                MensajeError = "El teléfono es obligatorio.";
                await CargarPaginaAsync(proveedorId);
                return Page();
            }

            await _proveedorService.ActualizarTelefonoAsync(personaId, telefonoId, telefono);
            _log.Information("Teléfono {TelefonoId} actualizado para el proveedor {ProveedorId}.", telefonoId, proveedorId);
            MensajeOk = "Teléfono actualizado correctamente.";
            return RedirectToPage(new { proveedorId });

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostActualizarTelefonoAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostActualizarTelefonoAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProveedorId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostEliminarTelefonoAsync(int proveedorId, int personaId, int telefonoId)
    {
        try
        {
            await _proveedorService.EliminarTelefonoAsync(personaId, telefonoId);
            _log.Information("Teléfono {TelefonoId} eliminado para el proveedor {ProveedorId}.", telefonoId, proveedorId);
            MensajeOk = "Teléfono eliminado correctamente.";
            return RedirectToPage(new { proveedorId });

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostEliminarTelefonoAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostEliminarTelefonoAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProveedorId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostAgregarEmailAsync(int proveedorId, int personaId)
    {
        try
        {
            ModelState.Clear();
            if (!TryValidateModel(EmailInput, nameof(EmailInput)))
            {
                await CargarPaginaAsync(proveedorId);
                return Page();
            }

            await _proveedorService.AgregarEmailAsync(personaId, EmailInput.Email);
            _log.Information("Email agregado para el proveedor {ProveedorId}.", proveedorId);
            MensajeOk = "Email agregado correctamente.";
            return RedirectToPage(new { proveedorId });

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostAgregarEmailAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostAgregarEmailAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProveedorId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostActualizarEmailAsync(int proveedorId, int personaId, int emailId, string email)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                MensajeError = "El email es obligatorio.";
                await CargarPaginaAsync(proveedorId);
                return Page();
            }

            await _proveedorService.ActualizarEmailAsync(personaId, emailId, email);
            _log.Information("Email {EmailId} actualizado para el proveedor {ProveedorId}.", emailId, proveedorId);
            MensajeOk = "Email actualizado correctamente.";
            return RedirectToPage(new { proveedorId });

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostActualizarEmailAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostActualizarEmailAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProveedorId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostEliminarEmailAsync(int proveedorId, int personaId, int emailId)
    {
        try
        {
            await _proveedorService.EliminarEmailAsync(personaId, emailId);
            _log.Information("Email {EmailId} eliminado para el proveedor {ProveedorId}.", emailId, proveedorId);
            MensajeOk = "Email eliminado correctamente.";
            return RedirectToPage(new { proveedorId });

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostEliminarEmailAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostEliminarEmailAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProveedorId);
            return Page();
        }
    }

    private async Task CargarPaginaSeguroAsync(int? proveedorId)
    {
        try
        {
            await CargarPaginaAsync(proveedorId);
        }
        catch (Exception ex)
        {
            _log.Error(ex, "No se pudieron recargar los datos de proveedores para {ProveedorId}.", proveedorId);
            MensajeError ??= "No se pudieron cargar todos los datos de la página.";
        }
    }

    private async Task CargarPaginaAsync(int? proveedorId)
    {
        Proveedores = await _proveedorService.ObtenerProveedoresAsync();
        ProveedorId = proveedorId;

        if (proveedorId.HasValue)
        {
            ProveedorSeleccionado = await _proveedorService.ObtenerDetalleProveedorAsync(proveedorId.Value);
            if (ProveedorSeleccionado is not null)
            {
                ProveedorInput = new ProveedorForm
                {
                    CUIT = ProveedorSeleccionado.Cuit ?? string.Empty,
                    RazonSocial = ProveedorSeleccionado.Nombre
                };
            }
        }
    }
}
