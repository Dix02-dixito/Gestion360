using Gestion360.Application.Abastecimiento;
using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Gestion360.Api.Controllers;

/// <summary>Catálogo de proveedores con su deuda actual.</summary>
[Route("api/v1/proveedores")]
public sealed class ProveedoresController(ISender bus) : ArchivablesController(bus, RecursoComercial.Proveedor)
{
    /// <summary>Busca y pagina proveedores con su deuda actual.</summary>
    [HttpGet, ProducesResponseType<Pagina<ProveedorDto>>(200)]
    public Task<Pagina<ProveedorDto>> Listar([FromQuery] FiltrosAbastecimiento filtros, CancellationToken ct) =>
        Bus.Send(new ListarProveedores(filtros), ct);

    /// <summary>Consulta la ficha completa y su versión actual.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<ProveedorDto>(200)]
    public Task<ProveedorDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerProveedor(id), ct);

    /// <summary>Agrega un registro al catálogo de proveedores con su deuda actual.</summary>
    [HttpPost, ProducesResponseType<ProveedorDto>(200)]
    public Task<ProveedorDto> Crear(DatosProveedor datos, CancellationToken ct) =>
        Bus.Send(new GuardarProveedor(null, datos), ct);

    /// <summary>Actualiza la ficha usando la versión recibida al consultarla.</summary>
    [HttpPut("{id:guid}"), ProducesResponseType<ProveedorDto>(200)]
    public Task<ProveedorDto> Actualizar(Guid id, DatosProveedor datos, CancellationToken ct) =>
        Bus.Send(new GuardarProveedor(id, datos), ct);
}

/// <summary>Catálogo de materias primas, existencias y costos.</summary>
[Route("api/v1/materias-primas")]
public sealed class MateriasPrimasController(ISender bus) : ArchivablesController(bus, RecursoComercial.MateriaPrima)
{
    /// <summary>Busca y pagina materias primas, existencias y costos.</summary>
    [HttpGet, ProducesResponseType<Pagina<MateriaPrimaDto>>(200)]
    public Task<Pagina<MateriaPrimaDto>> Listar([FromQuery] FiltrosMaterias filtros, CancellationToken ct) =>
        Bus.Send(new ListarMaterias(filtros), ct);

    /// <summary>Consulta la ficha completa y su versión actual.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<MateriaPrimaDto>(200)]
    public Task<MateriaPrimaDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerMateria(id), ct);

    /// <summary>Agrega un registro al catálogo de materias primas, existencias y costos.</summary>
    [HttpPost, ProducesResponseType<MateriaPrimaDto>(200)]
    public Task<MateriaPrimaDto> Crear(DatosMateriaPrima datos, CancellationToken ct) =>
        Bus.Send(new GuardarMateria(null, datos), ct);

    /// <summary>Actualiza la ficha usando la versión recibida al consultarla.</summary>
    [HttpPut("{id:guid}"), ProducesResponseType<MateriaPrimaDto>(200)]
    public Task<MateriaPrimaDto> Actualizar(Guid id, DatosMateriaPrima datos, CancellationToken ct) =>
        Bus.Send(new GuardarMateria(id, datos), ct);
}

/// <summary>Catálogo de recetas de producción y sus insumos.</summary>
[Route("api/v1/recetas")]
public sealed class RecetasController(ISender bus) : ArchivablesController(bus, RecursoComercial.Receta)
{
    /// <summary>Busca y pagina recetas de producción y sus insumos.</summary>
    [HttpGet, ProducesResponseType<Pagina<RecetaResumenDto>>(200)]
    public Task<Pagina<RecetaResumenDto>> Listar([FromQuery] FiltrosRecetas filtros, CancellationToken ct) =>
        Bus.Send(new ListarRecetas(filtros), ct);

    /// <summary>Consulta la ficha completa y su versión actual.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<RecetaDto>(200)]
    public Task<RecetaDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerReceta(id), ct);

    /// <summary>Agrega un registro al catálogo de recetas de producción y sus insumos.</summary>
    [HttpPost, ProducesResponseType<RecetaDto>(200)]
    public Task<RecetaDto> Crear(DatosReceta datos, CancellationToken ct) =>
        Bus.Send(new GuardarReceta(null, datos), ct);

    /// <summary>Actualiza la ficha usando la versión recibida al consultarla.</summary>
    [HttpPut("{id:guid}"), ProducesResponseType<RecetaDto>(200)]
    public Task<RecetaDto> Actualizar(Guid id, DatosReceta datos, CancellationToken ct) =>
        Bus.Send(new GuardarReceta(id, datos), ct);

    /// <summary>Calcula costo de materiales, distribución porcentual, costo unitario y margen.</summary>
    [HttpGet("{id:guid}/costeo"), ProducesResponseType<CosteoDto>(200)]
    public Task<CosteoDto> Costeo(Guid id, CancellationToken ct) => Bus.Send(new CostearReceta(id), ct);

    /// <summary>Estima margen y ganancias por unidad y por lote sin modificar precios.</summary>
    [HttpGet("{id:guid}/simular-precio"), ProducesResponseType<SimulacionPrecioDto>(200)]
    public Task<SimulacionPrecioDto> SimularPrecio(Guid id, [FromQuery] decimal precio, CancellationToken ct) =>
        Bus.Send(new SimularPrecio(id, precio), ct);

    /// <summary>Indica el máximo de lotes y el faltante de cada materia prima.</summary>
    [HttpGet("{id:guid}/disponibilidad"), ProducesResponseType<DisponibilidadDto>(200)]
    public Task<DisponibilidadDto> Disponibilidad(Guid id, CancellationToken ct, [FromQuery] int lotes = 1) =>
        Bus.Send(new Disponibilidad(id, lotes), ct);
}
