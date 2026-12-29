using Gestion360.Application.Configuracion;
using Gestion360.Application.Personal;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Gestion360.Api.Controllers;

/// <summary>Operaciones de archivado con historial del espacio personal.</summary>
public abstract class PersonalArchivableController(ISender bus, RecursoPersonal recurso) : PrivadoController(bus)
{
    /// <summary>Archiva la ficha y revierte su movimiento si corresponde.</summary>
    [HttpPatch("{id:guid}/archivar"), ProducesResponseType(204)]
    public Task<IActionResult> Archivar(Guid id, CancellationToken ct) => Ejecutar(new CambiarEstadoPersonal(recurso, id, true), ct);

    /// <summary>Retira la ficha de la vista activa y conserva su historial.</summary>
    [HttpDelete("{id:guid}"), ProducesResponseType(204)]
    public Task<IActionResult> Eliminar(Guid id, CancellationToken ct) => Archivar(id, ct);

    /// <summary>Restaura la ficha y comprueba el saldo antes de reponer un movimiento.</summary>
    [HttpPatch("{id:guid}/restaurar"), ProducesResponseType(204)]
    public Task<IActionResult> Restaurar(Guid id, CancellationToken ct) => Ejecutar(new CambiarEstadoPersonal(recurso, id, false), ct);
}

/// <summary>Resumen y planificación de Mi día a día.</summary>
[Route("api/v1/personal")]
public sealed class PersonalController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Consulta ingresos, gastos, metas, presupuesto y comparativo de seis meses.</summary>
    [HttpGet("dashboard"), ProducesResponseType<DashboardPersonalDto>(200)]
    public Task<DashboardPersonalDto> Dashboard([FromQuery] DashboardPersonal filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Agrupa cobros, pagos y recordatorios por día de Lima con sus totales mensuales.</summary>
    [HttpGet("calendario"), ProducesResponseType<CalendarioPersonalDto>(200)]
    public Task<CalendarioPersonalDto> Calendario([FromQuery] CalendarioPersonal filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Simula reducciones de gastos hormiga y calcula el plazo de la meta sin guardar movimientos.</summary>
    [HttpPost("simulador"), ProducesResponseType<SimulacionAhorroDto>(200)]
    public Task<SimulacionAhorroDto> Simular(SimularAhorro datos, CancellationToken ct) => Bus.Send(datos, ct);

    /// <summary>Calcula ahorro acumulado, mejor mes, tasa de ahorro y gastos por categoría.</summary>
    [HttpGet("reportes"), ProducesResponseType<ReportesPersonalesDto>(200)]
    public Task<ReportesPersonalesDto> Reportes([FromQuery] ReportesPersonales filtros, CancellationToken ct) => Bus.Send(filtros, ct);
}

/// <summary>Objetivos de ahorro del administrador.</summary>
[Route("api/v1/personal/metas")]
public sealed class MetasController(ISender bus) : PersonalArchivableController(bus, RecursoPersonal.Meta)
{
    /// <summary>Guarda una meta y calcula la cuota mensual si se omite.</summary>
    [HttpPost, ProducesResponseType<MetaAhorroDto>(200)]
    public Task<MetaAhorroDto> Crear(CrearMeta datos, CancellationToken ct) => Bus.Send(datos, ct);

    /// <summary>Busca metas por nombre, estado y fecha.</summary>
    [HttpGet, ProducesResponseType<Pagina<MetaAhorroDto>>(200)]
    public Task<Pagina<MetaAhorroDto>> Listar([FromQuery] ListarMetas filtros, CancellationToken ct) => Bus.Send(filtros, ct);
}

/// <summary>Presupuestos mensuales por categoría de gasto.</summary>
[Route("api/v1/personal/presupuestos")]
public sealed class PresupuestosController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Calcula gasto real, disponible diario y alertas del 85 % y 100 %.</summary>
    [HttpGet, ProducesResponseType<PresupuestosDto>(200)]
    public Task<PresupuestosDto> Listar([FromQuery] ListarPresupuestos filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Asigna el límite de una categoría para el mes. En ediciones requiere rowVersion.</summary>
    [HttpPut("{categoriaId:guid}"), ProducesResponseType<PresupuestoDto>(200)]
    public Task<PresupuestoDto> Guardar(Guid categoriaId, DatosPresupuesto datos, CancellationToken ct) =>
        Bus.Send(new GuardarPresupuesto(categoriaId, datos), ct);

    /// <summary>Copia límites del mes indicado al siguiente y conserva los existentes salvo sobrescritura explícita.</summary>
    [HttpPost("copiar"), ProducesResponseType<CopiaPresupuestosDto>(200)]
    public Task<CopiaPresupuestosDto> Copiar(CopiarPresupuestos datos, CancellationToken ct) => Bus.Send(datos, ct);
}
