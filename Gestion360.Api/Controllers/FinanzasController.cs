using Gestion360.Application.Abastecimiento;
using Gestion360.Application.Archivos;
using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Application.Finanzas;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Gestion360.Api.Controllers;

/// <summary>Ingresos y egresos comerciales.</summary>
[Route("api/v1/finanzas")]
public sealed class FinanzasController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Registra un ingreso o egreso, actualiza la cuenta y permite indicar una recurrencia mensual.</summary>
    [HttpPost("movimientos"), ProducesResponseType<MovimientoDto>(200)]
    public Task<MovimientoDto> Registrar(RegistrarMovimiento datos, CancellationToken ct) => Bus.Send(datos, ct);

    /// <summary>Detiene futuras ejecuciones y conserva los importes ya registrados.</summary>
    [HttpPatch("movimientos/{id:guid}/detener-recurrencia"), ProducesResponseType<MovimientoDto>(200)]
    public Task<MovimientoDto> DetenerRecurrencia(Guid id, CancellationToken ct) => Bus.Send(new DetenerRecurrencia(id), ct);

    /// <summary>Sube un PDF o imagen de hasta 5 MiB y devuelve el identificador para comprobanteId.</summary>
    [HttpPost("comprobantes"), Consumes("multipart/form-data"), RequestSizeLimit(Imagenes.MaximoBytes + 65536)]
    [ProducesResponseType<AdjuntoCompraDto>(200), ProducesResponseType<ProblemDetails>(413)]
    public async Task<AdjuntoCompraDto> SubirComprobante(IFormFile archivo, CancellationToken ct)
    {
        await using var contenido = archivo.OpenReadStream();
        return await Bus.Send(new SubirComprobante(contenido, archivo.FileName, archivo.Length), ct);
    }
}

/// <summary>Categorías de ingresos y egresos del negocio.</summary>
[Route("api/v1/finanzas/categorias")]
public sealed class CategoriasFinancierasController(ISender bus) : ArchivablesController(bus, RecursoComercial.CategoriaFinanciera)
{
    /// <summary>Devuelve acumulados del mes de Lima y porcentajes por tipo de movimiento.</summary>
    [HttpGet, ProducesResponseType<Pagina<CategoriaFinancieraDto>>(200)]
    public Task<Pagina<CategoriaFinancieraDto>> Listar([FromQuery] ListarCategoriasFinancieras filtros, CancellationToken ct) =>
        Bus.Send(filtros, ct);

    /// <summary>Consulta una categoría y su participación en el mes actual.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<CategoriaFinancieraDto>(200)]
    public Task<CategoriaFinancieraDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerCategoriaFinanciera(id), ct);

    /// <summary>Crea una categoría de tipo Ingreso o Egreso.</summary>
    [HttpPost, ProducesResponseType<CategoriaFinancieraDto>(200)]
    public Task<CategoriaFinancieraDto> Crear(DatosCategoriaFinanciera datos, CancellationToken ct) =>
        Bus.Send(new GuardarCategoriaFinanciera(null, datos), ct);

    /// <summary>Edita una categoría. El tipo queda fijo al registrar sus primeros movimientos.</summary>
    [HttpPut("{id:guid}"), ProducesResponseType<CategoriaFinancieraDto>(200)]
    public Task<CategoriaFinancieraDto> Actualizar(Guid id, DatosCategoriaFinanciera datos, CancellationToken ct) =>
        Bus.Send(new GuardarCategoriaFinanciera(id, datos), ct);
}

/// <summary>Caja comercial y arqueos.</summary>
[Route("api/v1/caja")]
public sealed class CajaController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Consulta movimientos por periodo, cuenta, tipo, origen, categoría, estado o recurrencia.</summary>
    [HttpGet("movimientos"), ProducesResponseType<Pagina<MovimientoDto>>(200)]
    public Task<Pagina<MovimientoDto>> Movimientos([FromQuery] FiltrosCaja filtros, CancellationToken ct) =>
        Bus.Send(new ListarCaja(filtros), ct);

    /// <summary>Concilia saldos iniciales y finales, flujos diarios, transferencias y anulaciones por periodo.</summary>
    [HttpGet("resumen"), ProducesResponseType<ResumenCajaDto>(200)]
    public Task<ResumenCajaDto> Resumen([FromQuery] ResumenCaja filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Revierte un movimiento, ambos lados de una transferencia o un abono a proveedor. Protege los documentos de inventario.</summary>
    [HttpPost("movimientos/{id:guid}/anular"), ProducesResponseType<MovimientoDto>(200)]
    public Task<MovimientoDto> Anular(Guid id, CancellationToken ct) => Bus.Send(new AnularMovimiento(id), ct);

    /// <summary>Guarda el arqueo, la diferencia y la observación sin ajustar automáticamente el saldo.</summary>
    [HttpPost("cierre"), ProducesResponseType<CierreDto>(200)]
    public Task<CierreDto> Cerrar(CerrarCaja datos, CancellationToken ct) => Bus.Send(datos, ct);

    /// <summary>Lista los cierres del negocio por cuenta y fecha.</summary>
    [HttpGet("cierres"), ProducesResponseType<Pagina<CierreDto>>(200)]
    public Task<Pagina<CierreDto>> Cierres([FromQuery] ListarCierres filtros, CancellationToken ct) => Bus.Send(filtros, ct);
}
