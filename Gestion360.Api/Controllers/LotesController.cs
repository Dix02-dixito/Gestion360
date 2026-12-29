using Gestion360.Application.Abastecimiento;
using Gestion360.Application.Configuracion;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Gestion360.Api.Controllers;

/// <summary>Control de la producción y sus rendimientos.</summary>
[Route("api/v1/lotes")]
public sealed class LotesController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Compara el plan con las unidades reales, desperdicio, costos y rendimiento de cada lote.</summary>
    [HttpGet, ProducesResponseType<Pagina<LoteResumenDto>>(200)]
    public Task<Pagina<LoteResumenDto>> Listar([FromQuery] ListarLotes filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Devuelve el costo registrado y el detalle del consumo real de materias primas.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<LoteDto>(200)]
    public Task<LoteDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerLote(id), ct);

    /// <summary>Consume insumos y, si se indica unidadesObtenidas, ingresa el producto terminado.</summary>
    [HttpPost, ProducesResponseType<LoteDto>(200)]
    public Task<LoteDto> Crear(CrearLote datos, CancellationToken ct) => Bus.Send(datos, ct);

    /// <summary>Cierra un lote en proceso y da entrada al producto final una sola vez.</summary>
    [HttpPost("{id:guid}/terminar"), ProducesResponseType<LoteDto>(200)]
    public Task<LoteDto> Terminar(Guid id, ResultadoLote datos, CancellationToken ct) => Bus.Send(new TerminarLote(id, datos), ct);
}
