using DataServicio.Servicio;
using DataServicio.Tabla;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Serilog;
using System.ComponentModel.DataAnnotations;

namespace TornilloWeb.Pages.Admin.Productos;

public class ProductoEditModel : PageModel
{
    public sealed class ProductoForm
    {
        [Required, StringLength(200)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(240)]
        public string Rubros { get; set; } = string.Empty;

        [StringLength(240)]
        public string Sinonimos { get; set; } = string.Empty;

        [StringLength(30)]
        public string? Codigo { get; set; }

        [Range(0, int.MaxValue)]
        public int CantMinima { get; set; }

        [Range(0, int.MaxValue)]
        public int Cantidad { get; set; }

        [Range(0, 999999999)]
        public decimal PrecioUnitario { get; set; }

        public string? DescripcionDetallada { get; set; }
    }

    private static readonly HashSet<string> ExtensionesImagenPermitidas = new(StringComparer.OrdinalIgnoreCase)
    { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

    private readonly ProductoService _productoService;
    private readonly IWebHostEnvironment _environment;
    private readonly Serilog.ILogger _log = Log.ForContext<ProductoEditModel>();

    public ProductoEditModel(ProductoService productoService, IWebHostEnvironment environment)
    {
        _productoService = productoService;
        _environment = environment;
    }

    [BindProperty(SupportsGet = true)]
    public int? ProductoId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Buscar { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Tab { get; set; }

    [BindProperty]
    public ProductoForm ProductoInput { get; set; } = new();

    [BindProperty]
    public IFormFile? ImagenArchivo { get; set; }

    public List<ProductoTbl> Productos { get; private set; } = [];
    public ProductoTbl? ProductoSeleccionado { get; private set; }
    public List<ProductoImagenTbl> ImagenesProducto { get; private set; } = [];
    public bool EsEdicion => ProductoSeleccionado is not null;

    [TempData]
    public string? MensajeOk { get; set; }

    [TempData]
    public string? MensajeError { get; set; }

    public async Task OnGetAsync()
    {
        try
        {
            await CargarPaginaAsync(ProductoId);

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
            if (!TryValidateModel(ProductoInput, nameof(ProductoInput)))
            {
                await CargarPaginaAsync(null);
                return Page();
            }

            var producto = await _productoService.CrearProductoAsync(
                ProductoInput.Nombre,
                ProductoInput.Rubros,
                ProductoInput.Sinonimos,
                ProductoInput.Codigo,
                ProductoInput.Cantidad,
                ProductoInput.CantMinima,
                ProductoInput.PrecioUnitario,
                ProductoInput.DescripcionDetallada);

            _log.Information("Se creó el producto {ProductoId} desde ProductoEdit.", producto.ProductoId);
            MensajeOk = "Producto creado correctamente.";
            return RedirectToPage(new { productoId = producto.ProductoId });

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
            await CargarPaginaSeguroAsync(ProductoId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostActualizarAsync(int productoId)
    {
        try
        {
            ModelState.Clear();
            if (!TryValidateModel(ProductoInput, nameof(ProductoInput)))
            {
                await CargarPaginaAsync(productoId);
                return Page();
            }

            var actualizado = await _productoService.ActualizarProductoAsync(
                productoId,
                ProductoInput.Nombre,
                ProductoInput.Rubros,
                ProductoInput.Sinonimos,
                ProductoInput.Codigo,
                ProductoInput.Cantidad,
                ProductoInput.CantMinima,
                ProductoInput.PrecioUnitario,
                ProductoInput.DescripcionDetallada);
            if (!actualizado)
            {
                MensajeError = "El producto no existe.";
                return RedirectToPage();
            }

            _log.Information("Se actualizó el producto {ProductoId} desde ProductoEdit.", productoId);
            MensajeOk = "Producto actualizado correctamente.";
            return RedirectToPage(new { productoId });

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
            await CargarPaginaSeguroAsync(ProductoId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostEliminarProductoAsync(int productoId)
    {
        try
        {
            if (await _productoService.BajaLogicaProductoAsync(productoId))
            {
                _log.Information("Se desactivó el producto {ProductoId} desde ProductoEdit.", productoId);
                MensajeOk = "Producto desactivado correctamente.";
            }

            return RedirectToPage();

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostEliminarProductoAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostEliminarProductoAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProductoId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostAgregarImagenAsync(int productoId, bool esPrincipal)
    {
        try
        {
            if (ImagenArchivo is null || ImagenArchivo.Length == 0)
            {
                MensajeError = "Seleccione un archivo de imagen.";
                return RedirectToPage(new { productoId, tab = "imagenes" });
            }

            var extension = Path.GetExtension(ImagenArchivo.FileName);
            if (!ExtensionesImagenPermitidas.Contains(extension))
            {
                MensajeError = "Formato no permitido. Use .jpg, .jpeg, .png, .webp o .gif.";
                return RedirectToPage(new { productoId, tab = "imagenes" });
            }

            var nombreArchivo = $"{productoId}_{Guid.NewGuid():N}{extension}";
            var carpetaDestino = Path.Combine(_environment.WebRootPath, "img", "productos");
            Directory.CreateDirectory(carpetaDestino);

            var rutaCompleta = Path.Combine(carpetaDestino, nombreArchivo);
            await using (var stream = System.IO.File.Create(rutaCompleta))
            {
                await ImagenArchivo.CopyToAsync(stream);
            }

            await _productoService.AgregarImagenProductoAsync(productoId, nombreArchivo, esPrincipal);
            _log.Information("Se agregó la imagen {NombreArchivo} al producto {ProductoId}.", nombreArchivo, productoId);
            MensajeOk = "Imagen agregada correctamente.";
            return RedirectToPage(new { productoId, tab = "imagenes" });

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostAgregarImagenAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostAgregarImagenAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProductoId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostEliminarImagenAsync(int productoId, int productoImagenId)
    {
        try
        {
            var nombreArchivo = await _productoService.EliminarImagenProductoAsync(productoId, productoImagenId);
            if (nombreArchivo is null)
            {
                MensajeError = "La imagen no existe.";
                return RedirectToPage(new { productoId, tab = "imagenes" });
            }

            var rutaCompleta = Path.Combine(_environment.WebRootPath, "img", "productos", nombreArchivo);
            if (System.IO.File.Exists(rutaCompleta))
            {
                System.IO.File.Delete(rutaCompleta);
            }

            MensajeOk = "Imagen eliminada correctamente.";
            return RedirectToPage(new { productoId, tab = "imagenes" });

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostEliminarImagenAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostEliminarImagenAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProductoId);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostMarcarPrincipalAsync(int productoId, int productoImagenId)
    {
        try
        {
            await _productoService.MarcarImagenPrincipalAsync(productoId, productoImagenId);
            _log.Information("Se marcó la imagen {ProductoImagenId} como principal para el producto {ProductoId}.",
                productoImagenId, productoId);
            MensajeOk = "Imagen principal actualizada.";
            return RedirectToPage(new { productoId, tab = "imagenes" });

        }
        catch (Exception ex)
        {
            if (ex is InvalidOperationException or KeyNotFoundException)
            {
                _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnPostMarcarPrincipalAsync", ex.Message);
                MensajeError = ex.Message;
            }
            else
            {
                _log.Error(ex, "Error inesperado en {Handler}.", "OnPostMarcarPrincipalAsync");
                MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
            }
            await CargarPaginaSeguroAsync(ProductoId);
            return Page();
        }
    }

    private async Task CargarPaginaSeguroAsync(int? productoId)
    {
        try
        {
            await CargarPaginaAsync(productoId);
        }
        catch (Exception ex)
        {
            _log.Error(ex, "No se pudieron recargar los datos de productos para {ProductoId}.", productoId);
            MensajeError ??= "No se pudieron cargar todos los datos de la página.";
        }
    }

    private async Task CargarPaginaAsync(int? productoId)
    {
        Productos = string.IsNullOrWhiteSpace(Buscar)
            ? await _productoService.ListarUltimosProductosAsync(50)
            : await _productoService.BuscarProductosAsync(Buscar);

        if (productoId.HasValue)
        {
            ProductoSeleccionado = await _productoService.ObtenerProductoPorIdAsync(productoId.Value);

            if (ProductoSeleccionado is not null)
            {
                ProductoInput = new ProductoForm
                {
                    Nombre = ProductoSeleccionado.Nombre,
                    Rubros = ProductoSeleccionado.Rubros,
                    Sinonimos = ProductoSeleccionado.Sinonimos,
                    Codigo = ProductoSeleccionado.Codigo,
                    Cantidad = ProductoSeleccionado.Cantidad,
                    CantMinima = ProductoSeleccionado.CantMinima,
                    PrecioUnitario = ProductoSeleccionado.PrecioUnitario,
                    DescripcionDetallada = ProductoSeleccionado.DescripcionDetallada
                };

                ImagenesProducto = await _productoService.ObtenerImagenesProductoAsync(productoId.Value);
            }
        }

        if(Productos != null && Productos.Count > 0)
        {
            Productos  = Productos.OrderBy(p => p.Nombre).ToList();
        }
    }
}
