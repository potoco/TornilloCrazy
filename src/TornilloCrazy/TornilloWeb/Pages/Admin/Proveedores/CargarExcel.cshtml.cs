using Azure.Core;
using DataServicio.Modelo;
using DataServicio.Servicio;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;
using Serilog;
using System.ComponentModel.DataAnnotations;
using TornilloWeb.Servicio;

namespace TornilloWeb.Pages.Admin.Proveedores;

public class CargarExcelModel : PageModel
{
    public CargarExcelModel(IWebHostEnvironment environment, IMemoryCache memoryCache, ProveedorService proveedorService)
    {
        _environment = environment;
        _memoryCache = memoryCache;
        _proveedorService = proveedorService;
    }

    public List<ProveedorDto> Proveedores { get; private set; } = [];

    private const int PageSize = 10;
    private readonly IWebHostEnvironment _environment;
    private readonly IMemoryCache _memoryCache;
    private readonly ProveedorService _proveedorService;
    private readonly Serilog.ILogger _log = Log.ForContext<CargarExcelModel>();

    [BindProperty]
    public IFormFile? ArchivoExcel { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? LoteId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public string? FiltroDescripcion { get; set; }

    public List<ProductoFromExcelDto> Resultados { get; private set; } = [];
    [TempData] public string? MensajeError { get; set; }
    [TempData] public string? MensajeExito { get; set; }
    public string? NombreOriginalArchivo { get; private set; }
    public string? NombreArchivoGuardado { get; private set; }
    public string? FullPathArchivoGuardado { get; private set; }
    public int TotalItems { get; private set; }
    public int TotalPages { get; private set; }
    public bool TieneResultadosProcesados { get; private set; }

    public int CurrentPage => PageNumber < 1 ? 1 : PageNumber;
    public bool TienePaginacion => TotalPages > 1;
    public int StartRowNumber => TotalItems == 0 ? 0 : ((CurrentPage - 1) * PageSize) + 1;

    [BindProperty]
    [Required(ErrorMessage = "Debe seleccionar un proveedor")]
    public int? ProveedorId { get; set; }

    public IEnumerable<int> PaginasVisibles
    {
        get
        {
            if (TotalPages == 0)
            {
                return [];
            }

            var inicio = Math.Max(1, CurrentPage - 2);
            var fin = Math.Min(TotalPages, CurrentPage + 2);

            return Enumerable.Range(inicio, (fin - inicio) + 1);
        }
    }

    public PaginacionExcelModel Paginacion => new()
    {
        LoteId = LoteId,
        CurrentPage = CurrentPage,
        TotalPages = TotalPages,
        FiltroDescripcion = FiltroDescripcion,
        PaginasVisibles = PaginasVisibles
    };

    public async Task<IActionResult> OnGetAsync()
    {
        try
        {
            CargarDesdeCache();
            Proveedores = await _proveedorService.ObtenerProveedoresAsync();
            return Page();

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
            return Page();
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        _log.Information("Inicio de carga de archivo Excel. Archivo: {NombreArchivo}, Tamaño: {Tamaño}",
            ArchivoExcel?.FileName, ArchivoExcel?.Length ?? 0);

        try
        {
            if (ArchivoExcel is null || ArchivoExcel.Length == 0)
            {
                MensajeError = "Debe seleccionar un archivo Excel.";
                _log.Warning("La carga de Excel se canceló porque no se seleccionó un archivo.");
                return Page();
            }

            var extension = Path.GetExtension(ArchivoExcel.FileName);
            if (!string.Equals(extension, ".xlsx", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(extension, ".xls", StringComparison.OrdinalIgnoreCase))
            {
                MensajeError = "El archivo debe ser un Excel válido (.xlsx o .xls).";
                _log.Warning("La carga de Excel se canceló por una extensión no válida. Extensión: {Extension}", extension);
                return Page();
            }

            var targetDirectory = Path.Combine(_environment.ContentRootPath, "AppData", "tmp", "lprecios");
            Directory.CreateDirectory(targetDirectory);

            NombreOriginalArchivo = Path.GetFileName(ArchivoExcel.FileName);
            var baseName = Path.GetFileNameWithoutExtension(NombreOriginalArchivo);
            var safeBaseName = string.Join("_", baseName.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
            var uniqueSuffix = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            NombreArchivoGuardado = $"{safeBaseName}_{uniqueSuffix}{extension}";
            var fullPath = Path.Combine(targetDirectory, NombreArchivoGuardado);

            await using (var stream = System.IO.File.Create(fullPath))
            {
                await ArchivoExcel.CopyToAsync(stream);
            }

            var respuesta = BuildFromExcel.ExtraerData(fullPath);

            if (!respuesta.Exito)
            {
                MensajeError = string.IsNullOrWhiteSpace(respuesta.MensajeError)
                    ? "No se pudo procesar el archivo Excel."
                    : respuesta.MensajeError;
                _log.Warning("No se pudo procesar el archivo Excel {NombreArchivo}. Motivo: {Motivo}",
                    NombreArchivoGuardado, MensajeError);
                return Page();
            }

            var todosLosResultados = respuesta.Salida ?? [];

            LoteId = Guid.NewGuid().ToString("N");
            PageNumber = 1;
            FiltroDescripcion = null;

            _memoryCache.Set(LoteId, new ResultadoExcelCache
            {
                Items = todosLosResultados,
                NombreOriginalArchivo = NombreOriginalArchivo,
                NombreArchivoGuardado = NombreArchivoGuardado,
                FullPathArchivoGuardado = fullPath
            }, new MemoryCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromMinutes(30)
            });

            TieneResultadosProcesados = true;
            AplicarPaginacion(todosLosResultados);
            MensajeExito = $"Archivo cargado y procesado: {NombreArchivoGuardado}";
            Proveedores = await _proveedorService.ObtenerProveedoresAsync();

            _log.Information("Archivo Excel cargado y procesado correctamente. Lote: {LoteId}, Archivo: {NombreArchivo}, Productos: {Cantidad}",
                LoteId, NombreArchivoGuardado, todosLosResultados.Count);
            return Page();
        }
        catch (Exception ex)
        {
            _log.Error(ex, "Error inesperado al cargar o procesar el archivo Excel {NombreArchivo}.", ArchivoExcel?.FileName);
            MensajeError = "No se pudo procesar el archivo. Intente nuevamente.";
            await CargarDatosPaginaAsync();
            return Page();
        }
    }

    public async Task<IActionResult> OnPostAsociarExcelProveedor()
    {
        _log.Information("Inicio de asociación de archivo Excel. Proveedor: {ProveedorId}, Lote: {LoteId}",
            ProveedorId, LoteId);

        try
        {
            CargarDesdeCache();
            if (!ModelState.IsValid)
            {
                MensajeError = "Seleccione un proveedor válido antes de asociar el archivo.";
                _log.Warning("No se pudo asociar el Excel porque ModelState es inválido. Proveedor: {ProveedorId}, Lote: {LoteId}",
                    ProveedorId, LoteId);
                return RedirectToPage("/CargarExcel", new { LoteId, PageNumber, FiltroDescripcion });
            }

            if (string.IsNullOrWhiteSpace(FullPathArchivoGuardado) ||
                string.IsNullOrWhiteSpace(NombreArchivoGuardado) ||
                string.IsNullOrWhiteSpace(NombreOriginalArchivo))
            {
                MensajeError = "Los datos del archivo expiraron. Vuelva a cargar el Excel.";
                _log.Warning("No se pudo asociar el Excel porque no se encontraron los datos del lote {LoteId} en caché.", LoteId);
                return RedirectToPage("/CargarExcel", new { LoteId, PageNumber, FiltroDescripcion });
            }

            var targetDirectory = Path.Combine(_environment.ContentRootPath, "AppData", "Proveedores", $"Proveedor-{ProveedorId}");
            Directory.CreateDirectory(targetDirectory);
            System.IO.File.Copy(FullPathArchivoGuardado, Path.Combine(targetDirectory, NombreArchivoGuardado), true);

            var responseListp = await _proveedorService.RegistrarListaPrecioAsync(
                ProveedorId.Value,
                NombreArchivoGuardado,
                NombreOriginalArchivo);

            MensajeExito = $"Archivo asociado correctamente al proveedor seleccionado: {NombreOriginalArchivo}.";
            _log.Information("Archivo Excel asociado correctamente. Proveedor: {ProveedorId}, ListaPrecioId: {ListaPrecioId}, Archivo: {NombreArchivo}",
                ProveedorId, responseListp.ListaPrecioProveedorId, NombreArchivoGuardado);
            return RedirectToPage("CargarExcel", new { LoteId, PageNumber, FiltroDescripcion });
        }
        catch (Exception ex)
        {
            _log.Error(ex, "Error inesperado al asociar el archivo Excel al proveedor {ProveedorId}. Lote: {LoteId}.",
                ProveedorId, LoteId);
            MensajeError = "No se pudo asociar el archivo. Intente nuevamente.";
            await CargarDatosPaginaAsync();
            return Page();
        }
    }

    private async Task CargarDatosPaginaAsync()
    {
        try
        {
            CargarDesdeCache();
            Proveedores = await _proveedorService.ObtenerProveedoresAsync();
        }
        catch (Exception ex)
        {
            _log.Error(ex, "No se pudieron recargar los datos de la página de carga de Excel. Lote: {LoteId}", LoteId);
            MensajeError ??= "No se pudieron cargar todos los datos de la página.";
        }
    }

    private void CargarDesdeCache()
    {
        if (string.IsNullOrWhiteSpace(LoteId))
        {
            return;
        }

        if (!_memoryCache.TryGetValue<ResultadoExcelCache>(LoteId, out var cache) || cache is null)
        {
            MensajeError = "La sesión de resultados expiró. Vuelva a cargar el archivo Excel.";
            return;
        }

        NombreOriginalArchivo = cache.NombreOriginalArchivo;
        NombreArchivoGuardado = cache.NombreArchivoGuardado;
        FullPathArchivoGuardado = cache.FullPathArchivoGuardado;
        MensajeExito = string.IsNullOrWhiteSpace(NombreArchivoGuardado)
            ? "Archivo cargado y procesado."
            : $"Archivo cargado y procesado: {NombreArchivoGuardado}";

        TieneResultadosProcesados = true;
        var resultadosFiltrados = AplicarFiltroDescripcion(cache.Items);
        AplicarPaginacion(resultadosFiltrados);
    }

    private List<ProductoFromExcelDto> AplicarFiltroDescripcion(List<ProductoFromExcelDto> items)
    {
        var filtro = (FiltroDescripcion ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(filtro))
        {
            return items;
        }

        return items
            .Where(item => (item.Descripcion ?? [])
                .Any(d => !string.IsNullOrWhiteSpace(d.Descripcion)
                    && d.Descripcion!.Contains(filtro, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    private void AplicarPaginacion(List<ProductoFromExcelDto> todos)
    {
        TotalItems = todos.Count;
        TotalPages = TotalItems == 0 ? 0 : (int)Math.Ceiling(TotalItems / (double)PageSize);

        if (TotalPages == 0)
        {
            PageNumber = 1;
            Resultados = [];
            return;
        }

        if (PageNumber < 1)
        {
            PageNumber = 1;
        }
        else if (PageNumber > TotalPages)
        {
            PageNumber = TotalPages;
        }

        Resultados = todos
            .Skip((PageNumber - 1) * PageSize)
            .Take(PageSize)
            .ToList();
    }



}
