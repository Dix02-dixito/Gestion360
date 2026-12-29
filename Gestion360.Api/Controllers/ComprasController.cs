using Gestion360.Application.Abastecimiento;
using Gestion360.Application.Archivos;
using Gestion360.Application.Configuracion;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Gestion360.Api.Controllers;

/// <summary>Compras comerciales al contado y a crédito.</summary>
[Route("api/v1/compras")]
public sealed class ComprasController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Busca comprobantes por proveedor, condición, estado y fecha de compra.</summary>
    [HttpGet, ProducesResponseType<Pagina<CompraResumenDto>>(200)]
    public Task<Pagina<CompraResumenDto>> Listar([FromQuery] ListarCompras filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Consulta artículos, pagos, vencimiento, saldo y adjunto de una compra.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<CompraDto>(200)]
    public Task<CompraDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerCompra(id), ct);

    /// <summary>Ingresa productos o insumos y registra el egreso o la deuda en una transacción.</summary>
    [HttpPost, ProducesResponseType<CompraDto>(200)]
    public Task<CompraDto> Crear(CrearCompra datos, CancellationToken ct) => Bus.Send(datos, ct);

    /// <summary>Revierte existencias y pagos en sus cuentas originales si hay stock suficiente.</summary>
    [HttpPost("{id:guid}/anular"), ProducesResponseType<CompraDto>(200)]
    public Task<CompraDto> Anular(Guid id, CancellationToken ct) => Bus.Send(new AnularCompra(id), ct);

    /// <summary>Adjunta o reemplaza un comprobante privado PDF, PNG, JPEG o WebP de hasta 5 MB.</summary>
    [HttpPost("{id:guid}/adjunto"), Consumes("multipart/form-data"), RequestSizeLimit(Imagenes.MaximoBytes + 65536)]
    [ProducesResponseType<AdjuntoCompraDto>(200), ProducesResponseType<ProblemDetails>(413)]
    public async Task<AdjuntoCompraDto> Adjuntar(Guid id, IFormFile archivo, CancellationToken ct)
    {
        await using var contenido = archivo.OpenReadStream();
        return await Bus.Send(new AdjuntarCompra(id, contenido, archivo.FileName, archivo.Length), ct);
    }
}

/// <summary>Obligaciones del negocio.</summary>
[Route("api/v1/cuentas-por-pagar")]
public sealed class CuentasPorPagarController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Filtra por vencimiento, proveedor y estado. Incluye saldos y pagos sobre todo el filtro.</summary>
    [HttpGet, ProducesResponseType<PorPagarDto>(200)]
    public Task<PorPagarDto> Listar([FromQuery] ListarPorPagar filtros, CancellationToken ct) => Bus.Send(filtros, ct);
}

/// <summary>Pagos parciales o totales a proveedores.</summary>
[Route("api/v1/pagos-proveedor")]
public sealed class PagosProveedorController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Registra un egreso desde una cuenta del negocio y reduce la deuda.</summary>
    [HttpPost, ProducesResponseType<PagoProveedorDto>(200)]
    public Task<PagoProveedorDto> Registrar(PagarProveedor datos, CancellationToken ct) => Bus.Send(datos, ct);
}
