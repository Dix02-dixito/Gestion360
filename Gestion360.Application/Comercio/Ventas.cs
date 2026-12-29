using Gestion360.Application.Exportaciones;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Comercio;

public sealed record CrearVenta(List<ItemComercial> Items, MetodoPago Metodo, decimal MontoRecibido, Guid CuentaId,
    Guid? ClienteId = null, decimal Descuento = 0, DateTimeOffset? Vencimiento = null) : IRequest<VentaDto>, ITransaccional;
public sealed record AnularVenta(Guid Id) : IRequest<VentaDto>, ITransaccional;
public sealed record VerVenta(Guid Id) : IRequest<VentaDto>;
public sealed record Comprobante(Guid Id) : IRequest<ComprobanteDto>;
public sealed record ComprobanteDto(byte[] Contenido, string Numero);
public interface IComprobantes { byte[] Generar(Negocio negocio, VentaDto venta); }
public sealed record ListarVentas : FiltrosFecha, IRequest<VentasDto>
{
    public MetodoPago? Metodo { get; init; }
    public EstadoVenta? Estado { get; init; }
    public Guid? ClienteId { get; init; }
}

public sealed record VentaResumenDto(Guid Id, string Numero, Guid? ClienteId, string Cliente, DateTime Fecha,
    MetodoPago Metodo, decimal Total, decimal SaldoPendiente, EstadoVenta Estado, DateTime? Vencimiento, byte[] RowVersion);
public sealed record LineaVentaDto(Guid ProductoId, string Producto, int Cantidad, decimal PrecioUnitario,
    decimal CostoUnitario, decimal Descuento, decimal Total);
public sealed record VentaDto(Guid Id, string Numero, Guid? ClienteId, string Cliente, DateTime Fecha, MetodoPago Metodo,
    decimal Subtotal, decimal Descuento, decimal BaseImponible, decimal Igv, decimal Total, decimal MontoRecibido,
    decimal Vuelto, decimal SaldoPendiente, EstadoVenta Estado, DateTime? Vencimiento, DateTime? AnuladaEn,
    Guid? PedidoId, bool PreciosConIgv, List<LineaVentaDto> Items, List<CobroDto> Cobros, byte[] RowVersion);
public sealed record KpisVentas(int Cantidad, decimal Monto, decimal TicketPromedio, decimal PorCobrar);
public sealed record VentasDto(List<VentaResumenDto> Items, int Page, int PageSize, int TotalItems, int TotalPages, KpisVentas Kpis) : IPaginaInforme<VentaResumenDto>;

public sealed class Ventas(IDatos db, TimeProvider reloj, IComprobantes pdf) : IRequestHandler<CrearVenta, VentaDto>,
    IRequestHandler<AnularVenta, VentaDto>, IRequestHandler<ListarVentas, VentasDto>, IRequestHandler<VerVenta, VentaDto>,
    IRequestHandler<Comprobante, ComprobanteDto>
{
    public async Task<VentaDto> Handle(CrearVenta r, CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var negocio = await db.Exigir(db.Consultar<Negocio>(), ct);
        var cliente = r.ClienteId.HasValue ? await db.Activo<Cliente>(r.ClienteId.Value, "clienteId", ct) : null;
        var cuenta = await db.CuentaComercial(r.CuentaId, ct);
        var doc = await Operaciones.Preparar(db, r.Items, r.Descuento, negocio.PreciosConIgv, ct);
        Importe(r.MontoRecibido, "montoRecibido", true);
        var total = doc.Importes.Total;
        Exigir(r.Metodo == MetodoPago.Efectivo || r.MontoRecibido <= total, "montoRecibido", "Solo se da vuelto en efectivo.");
        var pago = Math.Min(total, r.MontoRecibido);
        var saldo = total - pago;
        if (saldo > 0)
        {
            Exigir(negocio.VentasAlCredito, "montoRecibido", "El negocio no admite ventas a crédito.");
            Exigir(cliente != null, "clienteId", "Selecciona un cliente para vender a crédito.");
            Exigir(r.Vencimiento == null || r.Vencimiento.Value.UtcDateTime >= ahora, "vencimiento", "El vencimiento debe ser futuro.");
        }
        var venta = Operaciones.Vender(db, doc, cliente, ahora, r.Metodo, r.MontoRecibido, saldo,
            r.Vencimiento?.UtcDateTime ?? ahora.AddDays(30));
        if (pago > 0) await Operaciones.Cobrar(db, cuenta, pago, ahora, r.Metodo, ct, venta);
        await db.Guardar(ct);
        return await Handle(new VerVenta(venta.Id), ct);
    }

    public async Task<VentasDto> Handle(ListarVentas f, CancellationToken ct)
    {
        f.Validar("fecha", "total", "numero", "estado", "saldoPendiente");
        var fechas = f.Fechas(reloj.GetUtcNow().UtcDateTime);
        var clientes = db.Leer<Cliente>(true);
        var q = db.Leer<Venta>().Where(v => v.Fecha >= fechas.Inicio && v.Fecha < fechas.Fin);
        if (f.Metodo != null) q = q.Where(v => v.Metodo == f.Metodo);
        if (f.Estado != null) q = q.Where(v => v.Situacion == f.Estado);
        if (f.ClienteId != null) q = q.Where(v => v.ClienteId == f.ClienteId);
        if (f.Texto.Length > 0) q = q.Where(v => v.Numero.Contains(f.Texto) ||
            (v.NombreCliente ?? clientes.Where(c => c.Id == v.ClienteId).Select(c => c.Nombre).FirstOrDefault() ?? "Cliente mostrador").Contains(f.Texto));
        var orden = f.SortBy switch
        {
            "total" => f.Orden(q, v => (double)v.Total),
            "numero" => f.Orden(q, v => v.Numero),
            "estado" => f.Orden(q, v => v.Situacion),
            "saldoPendiente" => f.Orden(q, v => (double)v.SaldoPendiente),
            _ => f.Orden(q, v => v.Fecha, true)
        };
        var items = await db.Listar(f.Corte(orden).Select(v => new VentaResumenDto(v.Id, v.Numero, v.ClienteId,
            v.NombreCliente ?? clientes.Where(c => c.Id == v.ClienteId).Select(c => c.Nombre).FirstOrDefault() ?? "Cliente mostrador",
            v.Fecha, v.Metodo, v.Total, v.SaldoPendiente, v.Situacion, v.Vencimiento, v.RowVersion)), ct);
        var n = await db.Contar(q, ct);
        var vigentes = q.Where(x => x.Situacion != EstadoVenta.Anulada);
        var cantidad = await db.Contar(vigentes, ct);
        var monto = await db.Sumar(vigentes.Select(x => x.Total), ct);
        var saldo = await db.Sumar(vigentes.Select(x => x.SaldoPendiente), ct);
        return new(items, f.Page, f.PageSize, n, (int)Math.Ceiling((decimal)n / f.PageSize),
            new(cantidad, monto, cantidad == 0 ? 0 : CalculoVenta.Redondear(monto / cantidad), saldo));
    }

    public async Task<VentaDto> Handle(VerVenta r, CancellationToken ct)
    {
        var v = await db.Exigir(db.Leer<Venta>().Where(x => x.Id == r.Id), ct);
        var cliente = v.NombreCliente ?? await db.Primero(db.Leer<Cliente>(true).Where(x => x.Id == v.ClienteId)
            .Select(x => x.Nombre), ct) ?? "Cliente mostrador";
        var items = await db.Listar(from d in db.Leer<VentaDetalle>()
                                    join p in db.Leer<Producto>(true) on d.ProductoId equals p.Id
                                    where d.VentaId == v.Id
                                    orderby d.Id
                                    select new LineaVentaDto(d.ProductoId, d.NombreProducto ?? p.Nombre, d.Cantidad,
                                        d.PrecioUnitario, d.CostoUnitario, d.Descuento, d.Total), ct);
        var cobros = await Cobros.Historial(db, v.Id, v.PedidoId, ct);
        return new(v.Id, v.Numero, v.ClienteId, cliente, v.Fecha, v.Metodo, v.Subtotal, v.Descuento, v.BaseImponible,
            v.Igv, v.Total, v.MontoRecibido, v.Vuelto, v.SaldoPendiente, v.Situacion, v.Vencimiento, v.AnuladaEn,
            v.PedidoId, v.PreciosConIgv ?? true, items, cobros, v.RowVersion);
    }

    public async Task<VentaDto> Handle(AnularVenta r, CancellationToken ct)
    {
        var venta = await db.Exigir(db.Consultar<Venta>().Where(v => v.Id == r.Id), ct);
        if (venta.Situacion == EstadoVenta.Anulada) throw new ErrorApi(409, "Esta venta ya fue anulada.");
        if (await db.Contar(db.Leer<Devolucion>(true).Where(d => d.VentaId == venta.Id &&
            (d.Situacion == EstadoDevolucion.Aprobada || (d.Estado != EstadoRegistro.Archivado && d.Situacion != EstadoDevolucion.Rechazada))), ct) > 0)
            throw new ErrorApi(409, "La venta ya tiene devoluciones pendientes o aprobadas.");
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var detalles = await db.Listar(db.Leer<VentaDetalle>().Where(d => d.VentaId == venta.Id), ct);
        var ids = detalles.Select(d => d.ProductoId).ToArray();
        var productos = (await db.Listar(db.ConArchivados<Producto>().Where(p => ids.Contains(p.Id)), ct)).ToDictionary(p => p.Id);
        foreach (var d in detalles)
            db.Stock(productos[d.ProductoId], d.Cantidad, TipoMovimientoInventario.AnulacionVenta, ahora, venta: venta.Id);

        var cobros = await db.Listar(db.Consultar<Cobro>().Where(c => c.AnuladoEn == null &&
            (c.VentaId == venta.Id || (venta.PedidoId != null && c.PedidoId == venta.PedidoId))), ct);
        foreach (var cobro in cobros)
        {
            var cuenta = await db.Exigir(db.ConArchivados<Cuenta>().Where(c => c.Id == cobro.CuentaId), ct);
            var ingreso = await db.Exigir(db.Consultar<MovimientoFinanciero>().Where(m => m.CobroId == cobro.Id), ct);
            if (ingreso.AnuladoEn != null) throw new ErrorApi(409, "El ingreso ya se revirtió.");
            await Operaciones.Egreso(db, cuenta, cobro.Monto, ahora, $"Anulación {venta.Numero}", ct, original: ingreso.Id);
            cobro.AnuladoEn = ahora;
            ingreso.AnuladoEn = ahora;
        }
        venta.Situacion = EstadoVenta.Anulada;
        venta.AnuladaEn = ahora;
        venta.SaldoPendiente = 0;
        await db.Guardar(ct);
        return await Handle(new VerVenta(venta.Id), ct);
    }

    public async Task<ComprobanteDto> Handle(Comprobante r, CancellationToken ct)
    {
        var venta = await Handle(new VerVenta(r.Id), ct);
        var negocio = await db.Exigir(db.Consultar<Negocio>(), ct);
        return new(pdf.Generar(negocio, venta), venta.Numero);
    }
}
