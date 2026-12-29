using Gestion360.Application.Configuracion;
using Gestion360.Application.Finanzas;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Gestion360.Api.Controllers;

/// <summary>Indicadores de gestión, rentabilidad y rotación de inventario.</summary>
[Route("api/v1/reportes")]
public sealed class ReportesController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Calcula ventas, devoluciones, costo, ingresos adicionales, gastos y utilidad del periodo.</summary>
    [HttpGet("estado-resultados"), ProducesResponseType<EstadoResultadosDto>(200)]
    public Task<EstadoResultadosDto> EstadoResultados([FromQuery] EstadoResultados filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Compara ingresos, costos, gastos y utilidad mes a mes.</summary>
    [HttpGet("comparativo-mensual"), ProducesResponseType<Pagina<MesComparativoDto>>(200)]
    public Task<Pagina<MesComparativoDto>> ComparativoMensual([FromQuery] ComparativoMensual filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Agrupa ventas por método y muestra por separado los cobros efectivamente recibidos.</summary>
    [HttpGet("ventas-por-metodo"), ProducesResponseType<Pagina<VentasMetodoDto>>(200)]
    public Task<Pagina<VentasMetodoDto>> VentasPorMetodo([FromQuery] VentasPorMetodo filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Calcula los márgenes bruto y neto de cada mes del periodo.</summary>
    [HttpGet("margen-mensual"), ProducesResponseType<Pagina<MesMargenDto>>(200)]
    public Task<Pagina<MesMargenDto>> MargenMensual([FromQuery] MargenMensual filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Analiza productos por ventas, rotación, margen y clase ABC. Incluye puntos para el gráfico de dispersión.</summary>
    [HttpGet("rendimiento-productos"), ProducesResponseType<RendimientoProductosDto>(200)]
    public Task<RendimientoProductosDto> RendimientoProductos([FromQuery] RendimientoProductos filtros, CancellationToken ct) =>
        Bus.Send(filtros, ct);

    /// <summary>Sugiere reposición o liquidación según la demanda de treinta días y las existencias.</summary>
    [HttpGet("recomendaciones"), ProducesResponseType<Pagina<RecomendacionDto>>(200)]
    public Task<Pagina<RecomendacionDto>> Recomendaciones([FromQuery] Recomendaciones filtros, CancellationToken ct) =>
        Bus.Send(filtros, ct);
}
