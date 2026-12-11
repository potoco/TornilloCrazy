using DataServicio.Modelo;
using DataServicio.Tabla;
using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace DataServicio.Servicio;

public class ProveedorService
{
    private readonly FerreteriaDbContext _dbContext;
    private readonly PersonaService _personaService;
    private readonly Serilog.ILogger _log = Log.ForContext<ProveedorService>();

    public ProveedorService(FerreteriaDbContext dbContext, PersonaService personaService)
    {
        _dbContext = dbContext;
        _personaService = personaService;
    }

    public Task<PersonaService.ProveedorPersonaDetalle?> ObtenerDetalleProveedorAsync(int proveedorId) =>
        _personaService.ObtenerDetalleProveedorAsync(proveedorId);

    public Task ActualizarDatosPersonaAsync(int personaId, string cuit, string razonSocial) =>
        _personaService.ActualizarDatosPersonaAsync(personaId, cuit, razonSocial);

    public Task AgregarDireccionAsync(int personaId, string calle, string? numero, string? piso, string? depto) =>
        _personaService.AgregarDireccionAsync(personaId, calle, numero, piso, depto);

    public Task ActualizarDireccionAsync(int personaId, int direccionId, string calle, string? numero, string? piso, string? depto) =>
        _personaService.ActualizarDireccionAsync(personaId, direccionId, calle, numero, piso, depto);

    public Task EliminarDireccionAsync(int personaId, int direccionId) =>
        _personaService.EliminarDireccionAsync(personaId, direccionId);

    public Task AgregarTelefonoAsync(int personaId, string telefono) =>
        _personaService.AgregarTelefonoAsync(personaId, telefono);

    public Task ActualizarTelefonoAsync(int personaId, int telefonoId, string telefono) =>
        _personaService.ActualizarTelefonoAsync(personaId, telefonoId, telefono);

    public Task EliminarTelefonoAsync(int personaId, int telefonoId) =>
        _personaService.EliminarTelefonoAsync(personaId, telefonoId);

    public Task AgregarEmailAsync(int personaId, string email) =>
        _personaService.AgregarEmailAsync(personaId, email);

    public Task ActualizarEmailAsync(int personaId, int emailId, string email) =>
        _personaService.ActualizarEmailAsync(personaId, emailId, email);

    public Task EliminarEmailAsync(int personaId, int emailId) =>
        _personaService.EliminarEmailAsync(personaId, emailId);

    public async Task<ProveedorDto> CrearProveedorAsync(string cuit, string razonSocial)
    {
        var persona = new PersonaTbl
        {
            CUIT = cuit.Trim(),
            Nombre = razonSocial.Trim(),
            Estado = 1
        };

        _dbContext.Personas.Add(persona);
        await _dbContext.SaveChangesAsync();

        var proveedor = new ProveedorTbl
        {
            PersonaId = persona.PersonaId,
            Estado = 1
        };

        _dbContext.Proveedores.Add(proveedor);
        await _dbContext.SaveChangesAsync();

        _log.Information("Proveedor creado. Id: {ProveedorId}, Persona: {PersonaId}.",
            proveedor.ProveedorId, persona.PersonaId);
        return new ProveedorDto(
            proveedor.ProveedorId,
            persona.PersonaId,
            persona.CUIT,
            persona.Nombre);
    }

    public async Task<List<ProveedorDto>> ObtenerProveedoresAsync()
    {
        return await _dbContext.Proveedores
            .AsNoTracking()
            .Where(p => p.Estado == 1)
            .Include(p => p.Persona)
            .Select(p => new ProveedorDto(
                p.ProveedorId,
                p.PersonaId,
                p.Persona.CUIT,
                p.Persona.Nombre))
            .ToListAsync();
    }

    public async Task<ProveedorDto?> ObtenerProveedorPorIdAsync(int proveedorId)
    {
        return await _dbContext.Proveedores
            .AsNoTracking()
            .Include(p => p.Persona)
            .Where(p => p.ProveedorId == proveedorId && p.Estado == 1)
            .Select(p => new ProveedorDto(
                p.ProveedorId,
                p.PersonaId,
                p.Persona.CUIT,
                p.Persona.Nombre))
            .FirstOrDefaultAsync();
    }

    public async Task BajaLogicaProveedorAsync(int proveedorId)
    {
        var proveedor = await _dbContext.Proveedores
            .FirstOrDefaultAsync(p => p.ProveedorId == proveedorId);

        if (proveedor is null)
            throw new KeyNotFoundException("Proveedor no encontrado.");

        proveedor.Estado = 0;
        await _dbContext.SaveChangesAsync();
        _log.Information("Proveedor desactivado. Id: {ProveedorId}.", proveedorId);
    }

    public async Task<ListaPrecioArchivoDto> RegistrarListaPrecioAsync(int proveedorId,string nombreArchivoGuid,string nombreArchivoOriginal)
    {
        var proveedorExiste = await _dbContext.Proveedores.AnyAsync(p => p.ProveedorId == proveedorId);
        if (!proveedorExiste)
            throw new KeyNotFoundException("Proveedor no encontrado.");

        var registro = new ListaPrecioProveedorTbl
        {
            ProveedorId = proveedorId,
            FecIngreso = DateTime.Now,
            NombreArchivo = nombreArchivoGuid,
            NombreArchivoOriginal = nombreArchivoOriginal
        };

        _dbContext.ListaPrecioProveedores.Add(registro);
        await _dbContext.SaveChangesAsync();

        _log.Information("Lista de precios registrada. Proveedor: {ProveedorId}, Lista: {ListaPrecioId}.",
            proveedorId, registro.ListaPrecioProveedorId);
        return new ListaPrecioArchivoDto(
            registro.ListaPrecioProveedorId,
            proveedorId,
            registro.FecIngreso,
            registro.NombreArchivo,
            registro.NombreArchivoOriginal);
    }

    public async Task AgregarItemPrecioAsync(int listaPrecioProveedorId, string descripcion, string lineaCruda)
    {
        if (listaPrecioProveedorId <= 0)
            throw new ArgumentOutOfRangeException(nameof(listaPrecioProveedorId), "La lista de precio es obligatoria.");

        var listaExiste = await _dbContext.ListaPrecioProveedores
            .AnyAsync(lp => lp.ListaPrecioProveedorId == listaPrecioProveedorId);

        if (!listaExiste)
            throw new KeyNotFoundException("La lista de precio no existe.");

        var item = new LisPreProDataTbl
        {
            Descripcion1 = descripcion.Trim(),
            LineaCruda = lineaCruda.Trim(),
            ListaPrecioProveedorId = listaPrecioProveedorId
        };

        _dbContext.LisPreProData.Add(item);
        await _dbContext.SaveChangesAsync();
    }

    public async Task<List<ListaPrecioProveedorTbl>> ObtenerListaPrecioSinProcesarAsync()
    {
        return await _dbContext.ListaPrecioProveedores
            .AsNoTracking()
            .Where(item => item.FecProcesamiento == null)
            .OrderBy(item => item.FecIngreso)
            .ToListAsync();
    }

    public async Task MarcarListaPrecioComoProcesadaAsync(int idPrecioLista)
    {
        var lista = await _dbContext.ListaPrecioProveedores
            .FirstOrDefaultAsync(lp => lp.ListaPrecioProveedorId == idPrecioLista);

        if (lista == null)
            throw new KeyNotFoundException("La lista de precio no existe.");

        lista.FecProcesamiento = DateTime.Now;
        await _dbContext.SaveChangesAsync();    
    }


    public async Task<List<ProveedorMaestroTbl>> ObtenerItemsProveedor(int cantidad=50)
    {
        return await _dbContext.ProveedorMaestros
            .AsNoTracking()
            .Where(item => item.EstadoRevisionIA == 0)
            .OrderBy(item => item.ProveedorMaestroId)
            .Take(cantidad)
            .ToListAsync();
    }

    public async Task GuardarItemMaestroAsync(string descripcion, int proveedorId)
    {
        //var salida = CompararLineasCrudas.EsLaMismaLineaLogica(descripcion, descripcion);
        //var existe = await _dbContext.ProveedorMaestros.AnyAsync(item => item.Descripcion1.ToLower() == descripcion.ToLower() && item.ProveedorId == proveedorId);
        var maestro = new ProveedorMaestroTbl
        {
            NombreCanonico = "",
            Descripcion1 = descripcion.ToUpper().Trim(),
            ProveedorId = proveedorId
        };
        _dbContext.ProveedorMaestros.Add(maestro);
        await _dbContext.SaveChangesAsync();
    }

    public async Task ActualizaryMarcarComoProcesados(List<ProveedorMaestroTbl> proveedorMaestroTbls)
    {
        var ids = proveedorMaestroTbls.Select(x => x.ProveedorMaestroId).ToList();

        var entidadesDb = await _dbContext.ProveedorMaestros
            .Where(pm => ids.Contains(pm.ProveedorMaestroId))
            .ToListAsync();

        foreach (var entidad in entidadesDb)
        {
            var origen = proveedorMaestroTbls
                .First(x => x.ProveedorMaestroId == entidad.ProveedorMaestroId);

            entidad.EstadoRevisionIA = 2;
            entidad.FechaRevisionIA = DateTime.Now;
            entidad.NombreCanonico = origen.NombreCanonico;
            entidad.RubrosJson = origen.RubrosJson;
            entidad.AtributosJson = origen.AtributosJson;
            entidad.SinonimosJson = origen.SinonimosJson;
            entidad.UsosJson = origen.UsosJson;
            entidad.JsonRaw = origen.JsonRaw;
            entidad.TextoVectorial = origen.TextoVectorial;
            entidad.DescripcionDetallada = origen.DescripcionDetallada;
            entidad.VectorEmbedding = origen.VectorEmbedding;
            entidad.ErrorMensaje = origen.ErrorMensaje;
        }
        await _dbContext.SaveChangesAsync();
    }
    public async Task MarcarItemsComoProcesados(List<ProveedorMaestroTbl> proveedorMaestroTbls)
    {
        var ids = proveedorMaestroTbls.Select(x => x.ProveedorMaestroId).ToList();

        await _dbContext.ProveedorMaestros
            .Where(pm => ids.Contains(pm.ProveedorMaestroId))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(pm => pm.EstadoRevisionIA, 2)
                .SetProperty(pm => pm.FechaRevisionIA, DateTime.Now)
            );
    }
    public async Task MarcarItemsEnProceso(List<ProveedorMaestroTbl> proveedorMaestroTbls)
    {
        var ids = proveedorMaestroTbls.Select(x => x.ProveedorMaestroId).ToList();

        await _dbContext.ProveedorMaestros
            .Where(pm => ids.Contains(pm.ProveedorMaestroId))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(pm => pm.EstadoRevisionIA, 1)
            );
    }

    public async Task<List<CandidatoDuplicadoDto>> BuscarProductoProveedor(string textoUsuario, float[] textoUsuarioVectorial, int top = 5)
    {
        var vectorConsulta = new SqlVector<float>(textoUsuarioVectorial);
        var candidatos = await _dbContext.ProveedorMaestros
            .AsNoTracking()
            .Where(p => p.VectorEmbedding != null)
            .Select(p => new CandidatoDuplicadoDto
            {
                ProveedorId = p.ProveedorId,
                NombreCanonico = p.NombreCanonico,
                AtributosJson = p.AtributosJson,
                // EF.Functions.VectorDistance traduce a VECTOR_DISTANCE('cosine', ...)
                Distancia = EF.Functions.VectorDistance("cosine", p.VectorEmbedding.Value, vectorConsulta)
            })
            .OrderBy(c => c.Distancia)
            .Take(top)
            .ToListAsync();
        return candidatos;

    }

    public async Task<List<ListaRevisionProductoMaestro>?> ObtenerItemsSinRevevisionParaMaestro()
    {
        List<ListaRevisionProductoMaestro>? candidatos;
        try
        {
            candidatos = await _dbContext.ProveedorMaestros
               .AsNoTracking()
               .Where(p => p.FechaSeleccionProducto == null && p.EstadoRevisionIA == 2)
               .Select(p => new ListaRevisionProductoMaestro(
                   p.ProveedorMaestroId,
                   p.VectorEmbedding,
                   new List<int>() // Aquí puedes agregar la lógica para obtener los IdSimilares si es necesario
               ))
               .ToListAsync();

        }
        catch (Exception ex)
        {
            candidatos = null;
            Console.WriteLine($"Error al obtener items sin revisión para maestro: {ex.Message}");
        }
        return candidatos;
    }
    public async Task<List<(int Id, string LineaCrudaBase)>> ObtenerListaCrudaByProveedor(
        int proveedorId)
    {
        var datos = await _dbContext.ProveedorMaestros
            .AsNoTracking()
            .Where(p => p.ProveedorId == proveedorId)
            .Select(p => new
            {
                p.ProveedorMaestroId,
                p.Descripcion1
            })
            .ToListAsync();

        return datos
            .Select(p => (
                Id: p.ProveedorMaestroId,
                LineaCrudaBase: p.Descripcion1
            ))
            .ToList();
    }

    public async Task ActualizarListaProveedorMaestroRevisada(List<int> listaIdParaActualizar)
    {
        await _dbContext.ProveedorMaestros
            .Where(pm => listaIdParaActualizar.Contains(pm.ProveedorMaestroId))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(pm => pm.FechaSeleccionProducto, DateTime.Now)
            );
    }
}

