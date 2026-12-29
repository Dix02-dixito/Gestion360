using Gestion360.Application.Exportaciones;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Comercio;

public enum TipoDocumento { Venta, Pedido }
public enum EstadoCobranza { PorCobrar, Vencida }
public sealed record CobroDto(Guid Id, Guid? VentaId, Guid? PedidoId, Guid CuentaId, decimal Monto,
    MetodoPago Metodo, DateTime Fecha, bool EsAnticipo, DateTime? AnuladoEn);
public sealed record RegistrarCobro(TipoDocumento Documento, Guid DocumentoId, decimal Monto, MetodoPago Metodo,
    Guid CuentaId, byte[]? RowVersion = null) : IRequest<CobroDto>, ITransaccional;
public sealed record CuentasPorCobrar : FiltrosFecha, IRequest<CarteraDto>
{
    public Guid? ClienteId { get; init; }
    public EstadoCobranza? Estado { get; init; }
    public TipoDocumento? Documento { get; init; }
}
public sealed record DeudaDto(TipoDocumento Documento, Guid DocumentoId, string Numero, Guid ClienteId, string Cliente,
    DateTime Fecha, DateTime? Vencimiento, decimal Total, decimal Saldo, EstadoCobranza Estado, byte[] RowVersion);
public sealed record DeudaClienteDto(Guid ClienteId, string Cliente, decimal Deuda);
public sealed record KpisCobranza(decimal Total, decimal Vencido, decimal Anticipos, decimal CobradoMes);
public sealed record CarteraDto(List<DeudaDto> Items, int Page, int PageSize, int TotalItems, int TotalPages,
    KpisCobranza Kpis, List<DeudaClienteDto> Ranking) : IPaginaInforme<DeudaDto>;

public sealed class Cobros(IDatos db, TimeProvider reloj) : IRequestHandler<RegistrarCobro, CobroDto>,
    IRequestHandler<CuentasPorCobrar, CarteraDto>
{
    internal static Task<List<CobroDto>> Historial(IDatos db, Guid? ventaId, Guid? pedidoId, CancellationToken ct) =>
        db.Listar(db.Leer<Cobro>().Where(c => (ventaId != null && c.VentaId == ventaId) ||
            (pedidoId != null && c.PedidoId == pedidoId)).OrderBy(c => c.Fecha)
            .Select(c => new CobroDto(c.Id, c.VentaId, c.PedidoId, c.CuentaId, c.Monto, c.Metodo, c.Fecha, c.EsAnticipo, c.AnuladoEn)), ct);

    public async Task<CobroDto> Handle(RegistrarCobro r, CancellationToken ct)
    {
        Importe(r.Monto, "monto");
        var cuenta = await db.CuentaComercial(r.CuentaId, ct);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        Venta? venta = null;
        Pedido? pedido = null;
        if (r.Documento == TipoDocumento.Venta)
        {
            venta = await db.Exigir(db.Consultar<Venta>().Where(v => v.Id == r.DocumentoId), ct);
            venta.VersionSiEnviada(r.RowVersion);
            Exigir(venta.Situacion == EstadoVenta.Parcial && r.Monto <= venta.SaldoPendiente, "monto", "El importe supera la deuda de la venta.");
            venta.SaldoPendiente -= r.Monto;
            if (venta.SaldoPendiente == 0) venta.Situacion = EstadoVenta.Pagada;
        }
        else
        {
            pedido = await db.Exigir(db.Consultar<Pedido>().Where(p => p.Id == r.DocumentoId), ct);
            pedido.VersionSiEnviada(r.RowVersion);
            Exigir(pedido.Situacion is not (EstadoPedido.Cancelado or EstadoPedido.Entregado) && r.Monto <= pedido.SaldoPendiente,
                "monto", "El importe supera la deuda del pedido.");
            pedido.SaldoPendiente -= r.Monto;
        }
        var c = await Operaciones.Cobrar(db, cuenta, r.Monto, ahora, r.Metodo, ct, venta, pedido);
        await db.Guardar(ct);
        return new(c.Id, c.VentaId, c.PedidoId, cuenta.Id, c.Monto, c.Metodo, c.Fecha, c.EsAnticipo, null);
    }

    public async Task<CarteraDto> Handle(CuentasPorCobrar f, CancellationToken ct)
    {
        f.Validar("vencimiento", "saldo", "cliente", "fecha", "numero");
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var rango = f.Fechas(ahora);
        var mes = Intervalo.Crear(ahora, "mes-actual", null, null);
        var clientes = db.Leer<Cliente>(true);
        if (f.ClienteId != null) clientes = clientes.Where(c => c.Id == f.ClienteId);
        var ventas = db.Leer<Venta>().Where(v => v.Situacion == EstadoVenta.Parcial && v.SaldoPendiente > 0);
        var pedidos = db.Leer<Pedido>().Where(p => p.Situacion != EstadoPedido.Cancelado && p.Situacion != EstadoPedido.Entregado);
        var documentos = new List<DeudaDto>();
        if (f.Documento != TipoDocumento.Pedido)
            documentos.AddRange(await db.Listar(from v in ventas
                                                join c in clientes on v.ClienteId equals c.Id
                                                where v.Fecha >= rango.Inicio && v.Fecha < rango.Fin
                                                select new DeudaDto(TipoDocumento.Venta, v.Id, v.Numero, c.Id, c.Nombre, v.Fecha, v.Vencimiento, v.Total,
                                                    v.SaldoPendiente, v.Vencimiento < ahora ? EstadoCobranza.Vencida : EstadoCobranza.PorCobrar, v.RowVersion), ct));
        if (f.Documento != TipoDocumento.Venta)
            documentos.AddRange(await db.Listar(from p in pedidos
                                                join c in clientes on p.ClienteId equals c.Id
                                                where p.Fecha >= rango.Inicio && p.Fecha < rango.Fin && p.SaldoPendiente > 0
                                                select new DeudaDto(TipoDocumento.Pedido, p.Id, p.Numero, c.Id, c.Nombre, p.Fecha, p.FechaEntrega, p.Total,
                                                    p.SaldoPendiente, p.FechaEntrega < ahora ? EstadoCobranza.Vencida : EstadoCobranza.PorCobrar, p.RowVersion), ct));
        var deudas = documentos.Where(d => (f.Estado == null || d.Estado == f.Estado) &&
            (d.Cliente.Contains(f.Texto, StringComparison.OrdinalIgnoreCase) || d.Numero.Contains(f.Texto, StringComparison.OrdinalIgnoreCase))).ToList();
        var orden = f.SortBy switch
        {
            "saldo" => deudas.OrderBy(d => d.Saldo),
            "cliente" => deudas.OrderBy(d => d.Cliente),
            "numero" => deudas.OrderBy(d => d.Numero),
            "fecha" => deudas.OrderBy(d => d.Fecha),
            _ => deudas.OrderBy(d => d.Vencimiento)
        };
        var estable = orden.ThenBy(d => d.DocumentoId);
        var pagina = f.Paginar(f.SortDir == "desc" ? estable.Reverse() : estable, deudas.Count);
        var ranking = deudas.GroupBy(d => new { d.ClienteId, d.Cliente })
            .Select(g => new DeudaClienteDto(g.Key.ClienteId, g.Key.Cliente, g.Sum(d => d.Saldo)))
            .OrderByDescending(d => d.Deuda).Take(10).ToList();
        var cobros = db.Leer<Cobro>().Where(c => c.AnuladoEn == null && c.Fecha >= mes.Inicio && c.Fecha <= ahora);
        if (f.ClienteId.HasValue)
        {
            var todas = db.Leer<Venta>();
            var todos = db.Leer<Pedido>(true);
            cobros = cobros.Where(c => todas.Any(v => v.Id == c.VentaId && v.ClienteId == f.ClienteId) ||
                                      todos.Any(p => p.Id == c.PedidoId && p.ClienteId == f.ClienteId));
            pedidos = pedidos.Where(p => p.ClienteId == f.ClienteId);
        }
        var kpis = new KpisCobranza(deudas.Sum(d => d.Saldo), deudas.Where(d => d.Estado == EstadoCobranza.Vencida).Sum(d => d.Saldo),
            await db.Sumar(pedidos.Select(p => p.Anticipo), ct), await db.Sumar(cobros.Select(c => c.Monto), ct));
        return new(pagina.Items, pagina.Page, pagina.PageSize, pagina.TotalItems, pagina.TotalPages, kpis, ranking);
    }
}
