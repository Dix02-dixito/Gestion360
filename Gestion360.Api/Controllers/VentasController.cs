using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Gestion360.Api.Controllers;

/// <summary>Punto de venta y comprobantes.</summary>
[Route("api/v1/ventas")]
public sealed class VentasController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Consulta ventas filtradas con cantidad, monto, ticket promedio y saldo por cobrar.</summary>
    [HttpGet, ProducesResponseType<VentasDto>(200)]
    public Task<VentasDto> Listar([FromQuery] ListarVentas filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Consulta las líneas de venta, IGV, pagos y vuelto.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<VentaDto>(200)]
    public Task<VentaDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerVenta(id), ct);

    /// <summary>Guarda la venta, descuenta stock y abona lo recibido sin incluir el vuelto.</summary>
    [HttpPost, ProducesResponseType<VentaDto>(200)]
    public Task<VentaDto> Crear(CrearVenta datos, CancellationToken ct) => Bus.Send(datos, ct);

    /// <summary>Anula la venta, restituye las unidades y revierte sus cobros.</summary>
    [HttpPost("{id:guid}/anular"), ProducesResponseType<VentaDto>(200)]
    public Task<VentaDto> Anular(Guid id, CancellationToken ct) => Bus.Send(new AnularVenta(id), ct);

    /// <summary>Descarga un comprobante interno de la venta en PDF.</summary>
    [HttpGet("{id:guid}/comprobante"), ProducesResponseType<FileContentResult>(200, "application/pdf")]
    public async Task<IActionResult> Comprobante(Guid id, CancellationToken ct)
    {
        var resultado = await Bus.Send(new Comprobante(id), ct);
        return File(resultado.Contenido, "application/pdf", $"Comprobante_{resultado.Numero}.pdf");
    }
}

/// <summary>Pedidos, tablero y seguimiento.</summary>
[Route("api/v1/pedidos")]
public sealed class PedidosController(ISender bus) : ArchivablesController(bus, RecursoComercial.Pedido)
{
    /// <summary>Filtra pedidos por cliente, período, estado y canal.</summary>
    [HttpGet, ProducesResponseType<Pagina<PedidoResumenDto>>(200)]
    public Task<Pagina<PedidoResumenDto>> Listar([FromQuery] FiltrosPedidos filtros, CancellationToken ct) => Bus.Send(new ListarPedidos(filtros), ct);

    /// <summary>Lista las columnas con su importe y conteo totales y las tarjetas paginadas.</summary>
    [HttpGet("kanban"), ProducesResponseType<List<ColumnaPedidoDto>>(200)]
    public Task<List<ColumnaPedidoDto>> Kanban([FromQuery] FiltrosPedidos filtros, CancellationToken ct) => Bus.Send(new Kanban(filtros), ct);

    /// <summary>Devuelve el detalle del pedido, sus cobros y su línea de tiempo.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<PedidoDto>(200)]
    public Task<PedidoDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerPedido(id), ct);

    /// <summary>Registra un pedido y su anticipo opcional.</summary>
    [HttpPost, ProducesResponseType<PedidoDto>(200)]
    public Task<PedidoDto> Crear(DatosPedido datos, CancellationToken ct) => Bus.Send(new GuardarPedido(null, datos), ct);

    /// <summary>Actualiza las líneas y condiciones de un pedido pendiente.</summary>
    [HttpPut("{id:guid}"), ProducesResponseType<PedidoDto>(200)]
    public Task<PedidoDto> Actualizar(Guid id, DatosPedido datos, CancellationToken ct) => Bus.Send(new GuardarPedido(id, datos), ct);

    /// <summary>Avanza al estado siguiente. La entrega genera la venta y descuenta las existencias.</summary>
    [HttpPatch("{id:guid}/estado"), ProducesResponseType<PedidoDto>(200)]
    public Task<PedidoDto> CambiarEstado(Guid id, EstadoPedidoInput datos, CancellationToken ct) => Bus.Send(new CambiarPedido(id, datos), ct);

    /// <summary>Cancela el pedido y deja pendiente el reembolso de los pagos recibidos.</summary>
    [HttpPost("{id:guid}/cancelar"), ProducesResponseType<PedidoDto>(200)]
    public Task<PedidoDto> Cancelar(Guid id, CancellationToken ct) => Bus.Send(new CambiarPedido(id, new(EstadoPedido.Cancelado)), ct);
}

/// <summary>Cuentas por cobrar del negocio.</summary>
[Route("api/v1")]
public sealed class CobrosController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Calcula la deuda por documento, vencimientos, anticipos y clientes con mayor deuda.</summary>
    [HttpGet("cuentas-por-cobrar"), ProducesResponseType<CarteraDto>(200)]
    public Task<CarteraDto> Listar([FromQuery] CuentasPorCobrar filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Aplica un pago al documento y abona el importe a la cuenta del negocio.</summary>
    [HttpPost("cobros"), ProducesResponseType<CobroDto>(200)]
    public Task<CobroDto> Registrar(RegistrarCobro datos, CancellationToken ct) => Bus.Send(datos, ct);
}

/// <summary>Devoluciones de productos y anticipos.</summary>
[Route("api/v1/devoluciones")]
public sealed class DevolucionesController(ISender bus) : ArchivablesController(bus, RecursoComercial.Devolucion)
{
    /// <summary>Lista devoluciones por estado, producto, documento y período.</summary>
    [HttpGet, ProducesResponseType<Pagina<DevolucionDto>>(200)]
    public Task<Pagina<DevolucionDto>> Listar([FromQuery] ListarDevoluciones filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Consulta el importe y la resolución de la devolución.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<DevolucionDto>(200)]
    public Task<DevolucionDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerDevolucion(id), ct);

    /// <summary>Solicita una devolución validando las unidades ya reclamadas.</summary>
    [HttpPost, ProducesResponseType<DevolucionDto>(200)]
    public Task<DevolucionDto> Crear(DatosDevolucion datos, CancellationToken ct) => Bus.Send(new GuardarDevolucion(null, datos), ct);

    /// <summary>Edita una solicitud sin resolver o la envía a revisión.</summary>
    [HttpPut("{id:guid}"), ProducesResponseType<DevolucionDto>(200)]
    public Task<DevolucionDto> Actualizar(Guid id, DatosDevolucion datos, CancellationToken ct) => Bus.Send(new GuardarDevolucion(id, datos), ct);

    /// <summary>Aprueba el reembolso, cambio o nota de crédito y registra los movimientos aplicables.</summary>
    [HttpPost("{id:guid}/aprobar"), ProducesResponseType<DevolucionDto>(200)]
    public Task<DevolucionDto> Aprobar(Guid id, Aprobacion? datos, CancellationToken ct) => Bus.Send(new ResolverDevolucion(id, true, datos), ct);

    /// <summary>Rechaza una devolución sin afectar caja ni inventario.</summary>
    [HttpPost("{id:guid}/rechazar"), ProducesResponseType<DevolucionDto>(200)]
    public Task<DevolucionDto> Rechazar(Guid id, CancellationToken ct) => Bus.Send(new ResolverDevolucion(id, false, null), ct);
}

/// <summary>Directorio de clientes.</summary>
[Route("api/v1/clientes")]
public sealed class ClientesController(ISender bus) : ArchivablesController(bus, RecursoComercial.Cliente)
{
    /// <summary>Lista clientes, compras acumuladas y saldo deudor.</summary>
    [HttpGet, ProducesResponseType<Pagina<ClienteDto>>(200)]
    public Task<Pagina<ClienteDto>> Listar([FromQuery] FiltrosCatalogo filtros, CancellationToken ct) => Bus.Send(new ListarClientes(filtros), ct);

    /// <summary>Obtiene los datos de contacto e indicadores del cliente.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<ClienteDto>(200)]
    public Task<ClienteDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerCliente(id), ct);

    /// <summary>Registra a una persona o empresa.</summary>
    [HttpPost, ProducesResponseType<ClienteDto>(200)]
    public Task<ClienteDto> Crear(DatosCliente datos, CancellationToken ct) => Bus.Send(new GuardarCliente(null, datos), ct);

    /// <summary>Actualiza un cliente con control de versión.</summary>
    [HttpPut("{id:guid}"), ProducesResponseType<ClienteDto>(200)]
    public Task<ClienteDto> Actualizar(Guid id, DatosCliente datos, CancellationToken ct) => Bus.Send(new GuardarCliente(id, datos), ct);
}
