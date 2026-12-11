using DataServicio.Servicio;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Serilog;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace TornilloWeb.Pages.Admin.Operacion;

public class VentaEditModel(VentaService ventas, ProductoService productosService) : PageModel
{
    [BindProperty, Range(1, int.MaxValue)] public int ClienteId { get; set; }
    [BindProperty, Range(0, 100)] public decimal IvaPorcentaje { get; set; } = 21;
    [BindProperty, StringLength(30000)] public string CarritoJson { get; set; } = "[]";
    [TempData] public string? MensajeOk { get; set; }
    [TempData] public string? MensajeError { get; set; }
    [TempData] public bool VentaIngresada { get; set; }
    public List<VentaService.ClienteOpcion> Clientes { get; private set; } = [];
    private readonly Serilog.ILogger _log = Log.ForContext<VentaEditModel>();
	public async Task OnGetAsync()
	{
		try
		{
			await CargarClientesAsync();
		}
		catch (Exception ex)
		{
			_log.Error(ex, "No se pudieron cargar los clientes para ingresar una venta.");
			MensajeError = "No se pudieron cargar los datos de la página.";
		}
	}

    public async Task<IActionResult> OnGetProductosAsync(string? buscar, int pagina = 1)
    {
        try
        {
            pagina = Math.Clamp(pagina, 1, 100000);
            var (productos, total) = await productosService.BuscarProductosParaVentaAsync(buscar, pagina, 10);
            _log.Information("Búsqueda de productos para venta. Texto: {Busqueda}, Página: {Pagina}, Total: {Total}.",
                buscar, pagina, total);

            var resultado = productos.OrderBy(p => p.Nombre).Select(p => new
            {
                id = p.ProductoId,
                nombre = p.Nombre,
                codigo = p.Codigo,
                stock = p.Cantidad,
                precio = p.PrecioUnitario,
                rubros = p.Rubros,
                sinonimos = p.Sinonimos,
                descripcion = p.DescripcionDetallada,
                imagen = p.Imagen
            });
            return new JsonResult(new { success = true, productos = resultado, total, pagina });
        }
        catch (InvalidOperationException ex)
        {
            _log.Warning(ex, "Búsqueda de productos rechazada. Texto: {Busqueda}: {Motivo}", buscar, ex.Message);
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return new JsonResult(new { success = false, error = "No se pudo realizar la búsqueda con esos datos." });
        }
        catch (Exception ex)
        {
            _log.Error(ex, "Error inesperado al buscar productos para la venta. Texto: {Busqueda}, Página: {Pagina}", buscar, pagina);
            Response.StatusCode = StatusCodes.Status500InternalServerError;
            return new JsonResult(new { success = false, error = "No se pudieron cargar los productos." });
        }
    }

    public async Task<IActionResult> OnPostIngresarAsync()
    {
        try
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var lineas = JsonSerializer.Deserialize<List<VentaService.Linea>>(CarritoJson,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    await ventas.IngresarAsync(ClienteId, IvaPorcentaje, lineas ?? []);
                    VentaIngresada = true;
                    MensajeOk = "Venta ingresada correctamente. Stock actualizado.";
                    return RedirectToPage();
                }
                catch (JsonException ex)
                {
                    _log.Warning(ex, "El carrito de la venta no es un JSON válido.");
                    ModelState.AddModelError(string.Empty, "El carrito no es válido.");
                }
                catch (InvalidOperationException ex)
                {
                    _log.Warning(ex, "No se pudo ingresar la venta del cliente {ClienteId}: {Motivo}.", ClienteId, ex.Message);
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
            }

            await CargarClientesAsync();
            return Page();
        }
        catch (Exception ex)
        {
            _log.Error(ex, "No se pudo ingresar la venta del cliente {ClienteId}.", ClienteId);
            MensajeError = "No se pudo ingresar la venta. No se guardaron cambios; intente nuevamente.";
            await CargarClientesSeguroAsync();
            return Page();
        }
    }

    private async Task CargarClientesSeguroAsync()
    {
        try
        {
            await CargarClientesAsync();
        }
        catch (Exception ex)
        {
            _log.Error(ex, "No se pudieron recargar los clientes después de un error en la venta.");
            MensajeError ??= "No se pudieron cargar todos los datos de la página.";
        }
    }

    private async Task CargarClientesAsync() => Clientes = await ventas.ObtenerClientesActivosAsync();
}
