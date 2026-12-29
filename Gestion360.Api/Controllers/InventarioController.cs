using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Gestion360.Api.Controllers;

/// <summary>Operaciones de archivado lógico para recursos comerciales.</summary>
public abstract class ArchivablesController(ISender bus, RecursoComercial recurso) : PrivadoController(bus)
{
    /// <summary>Archiva el registro y conserva su historial.</summary>
    [HttpPatch("{id:guid}/archivar"), ProducesResponseType(204)]
    public Task<IActionResult> Archivar(Guid id, CancellationToken ct) => Ejecutar(new CambiarArchivo(recurso, id, true), ct);

    /// <summary>Realiza un borrado lógico sujeto a las reglas de archivado.</summary>
    [HttpDelete("{id:guid}"), ProducesResponseType(204)]
    public Task<IActionResult> Eliminar(Guid id, CancellationToken ct) => Archivar(id, ct);

    /// <summary>Vuelve a activar un registro archivado.</summary>
    [HttpPatch("{id:guid}/restaurar"), ProducesResponseType(204)]
    public Task<IActionResult> Restaurar(Guid id, CancellationToken ct) => Ejecutar(new CambiarArchivo(recurso, id, false), ct);
}

/// <summary>Catálogo comercial del administrador.</summary>
[Route("api/v1/productos")]
public sealed class ProductosController(ISender bus) : ArchivablesController(bus, RecursoComercial.Producto)
{
    private const string Excel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>Busca por SKU o nombre y filtra por categoría, proveedor, estado y situación de stock.</summary>
    [HttpGet, ProducesResponseType<Pagina<ProductoDto>>(200)]
    public Task<Pagina<ProductoDto>> Listar([FromQuery] FiltrosProductos filtros, CancellationToken ct) =>
        Bus.Send(new ListarProductos(filtros), ct);

    /// <summary>Consulta ficha, ventas de seis meses e historial paginado de existencias.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<FichaProductoDto>(200)]
    public Task<FichaProductoDto> Obtener(Guid id, [FromQuery] FiltrosMovimientos filtros, CancellationToken ct) =>
        Bus.Send(new VerProducto(id, filtros), ct);

    /// <summary>Crea un producto con SKU único y saldo inicial.</summary>
    [HttpPost, ProducesResponseType<ProductoDto>(200)]
    public Task<ProductoDto> Crear(DatosProducto datos, CancellationToken ct) => Bus.Send(new GuardarProducto(null, datos), ct);

    /// <summary>Edita un producto sin modificar directamente sus existencias.</summary>
    [HttpPut("{id:guid}"), ProducesResponseType<ProductoDto>(200)]
    public Task<ProductoDto> Actualizar(Guid id, DatosProducto datos, CancellationToken ct) => Bus.Send(new GuardarProducto(id, datos), ct);

    /// <summary>Descarga la plantilla Excel y las categorías y RUC del negocio.</summary>
    [HttpGet("plantilla-importacion"), ProducesResponseType<FileContentResult>(200, Excel)]
    public async Task<IActionResult> Plantilla(CancellationToken ct) =>
        File(await Bus.Send(new PlantillaProductos(), ct), Excel, $"PlantillaProductos_{DateTime.UtcNow:yyyy-MM-dd}.xlsx");

    /// <summary>Importa en una sola transacción hasta 1000 productos de la plantilla XLSX.</summary>
    [HttpPost("importar"), Consumes("multipart/form-data"), RequestSizeLimit(5308416)]
    [ProducesResponseType<ImportacionDto>(200), ProducesResponseType<ProblemDetails>(413)]
    public async Task<ImportacionDto> Importar(IFormFile archivo, CancellationToken ct)
    {
        await using var contenido = archivo.OpenReadStream();
        return await Bus.Send(new ImportarProductos(contenido, archivo.Length), ct);
    }
}

/// <summary>Grupos de productos.</summary>
[Route("api/v1/categorias")]
public sealed class CategoriasController(ISender bus) : ArchivablesController(bus, RecursoComercial.Categoria)
{
    /// <summary>Lista categorías con conteo de productos e importe vendido en el mes.</summary>
    [HttpGet, ProducesResponseType<Pagina<CategoriaDto>>(200)]
    public Task<Pagina<CategoriaDto>> Listar([FromQuery] FiltrosCatalogo filtros, CancellationToken ct) => Bus.Send(new ListarCategorias(filtros), ct);

    /// <summary>Consulta los indicadores de una categoría.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<CategoriaDto>(200)]
    public Task<CategoriaDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerCategoria(id), ct);

    /// <summary>Registra una categoría de producto.</summary>
    [HttpPost, ProducesResponseType<CategoriaDto>(200)]
    public Task<CategoriaDto> Crear(DatosCategoria datos, CancellationToken ct) => Bus.Send(new GuardarCategoria(null, datos), ct);

    /// <summary>Edita el nombre, descripción, color y estado de una categoría.</summary>
    [HttpPut("{id:guid}"), ProducesResponseType<CategoriaDto>(200)]
    public Task<CategoriaDto> Actualizar(Guid id, DatosCategoria datos, CancellationToken ct) => Bus.Send(new GuardarCategoria(id, datos), ct);
}

/// <summary>Existencias y trazabilidad de stock.</summary>
[Route("api/v1/inventario")]
public sealed class InventarioController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Devuelve unidades y valor del inventario para todo el filtro aplicado.</summary>
    [HttpGet("existencias"), ProducesResponseType<ExistenciasDto>(200)]
    public Task<ExistenciasDto> Existencias([FromQuery] FiltrosProductos filtros, CancellationToken ct) => Bus.Send(new Existencias(filtros), ct);

    /// <summary>Lista movimientos inmutables y la referencia al documento de origen.</summary>
    [HttpGet("movimientos"), ProducesResponseType<Pagina<MovimientoStockDto>>(200)]
    public Task<Pagina<MovimientoStockDto>> Movimientos([FromQuery] FiltrosMovimientos filtros, CancellationToken ct) =>
        Bus.Send(new ListarMovimientos(filtros), ct);

    /// <summary>Registra un aumento o disminución de stock con motivo y observación.</summary>
    [HttpPost("ajustes"), ProducesResponseType<AjusteDto>(200)]
    public Task<AjusteDto> Ajustar(AjustarStock datos, CancellationToken ct) => Bus.Send(datos, ct);
}

/// <summary>Catálogo para la caja.</summary>
[Route("api/v1/pos")]
public sealed class PosController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Busca productos activos que tengan existencias disponibles.</summary>
    [HttpGet("productos"), ProducesResponseType<Pagina<ProductoDto>>(200)]
    public Task<Pagina<ProductoDto>> Productos([FromQuery] FiltrosProductos filtros, CancellationToken ct) =>
        Bus.Send(new ListarProductos(filtros, true), ct);
}
