using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Comercio;

public sealed record ListarDevoluciones : FiltrosFecha, IRequest<Pagina<DevolucionDto>>
{
    public Guid? VentaId { get; init; }
    public Guid? PedidoId { get; init; }
    public Guid? ProductoId { get; init; }
    public EstadoDevolucion? Estado { get; init; }
    public bool Archivados { get; init; }
}
public sealed record VerDevolucion(Guid Id) : IRequest<DevolucionDto>;
public sealed record DatosDevolucion(Guid VentaId, Guid ProductoId, int Cantidad, string Motivo,
    SolucionDevolucion Solucion, bool ReingresarStock, bool EnRevision = false, byte[]? RowVersion = null);
public sealed record GuardarDevolucion(Guid? Id, DatosDevolucion Datos) : IRequest<DevolucionDto>, ITransaccional;
public sealed record Aprobacion(Guid? CuentaId = null, byte[]? RowVersion = null);
public sealed record ResolverDevolucion(Guid Id, bool Aprobar, Aprobacion? Datos) : IRequest<DevolucionDto>, ITransaccional;
public sealed record DevolucionDto(Guid Id, Guid? VentaId, Guid? PedidoId, Guid? ProductoId, int Cantidad, string Motivo,
    SolucionDevolucion Solucion, bool ReingresarStock, decimal Monto, EstadoDevolucion Estado, DateTime Fecha,
    DateTime? ResueltaEn, decimal CreditoAplicado, decimal CreditoDisponible, byte[] RowVersion);

public sealed class Devoluciones(IDatos db, TimeProvider reloj) : IRequestHandler<ListarDevoluciones, Pagina<DevolucionDto>>,
    IRequestHandler<GuardarDevolucion, DevolucionDto>, IRequestHandler<ResolverDevolucion, DevolucionDto>,
    IRequestHandler<VerDevolucion, DevolucionDto>
{
    private static DevolucionDto Ver(Devolucion d) => new(d.Id, d.VentaId, d.PedidoId, d.ProductoId, d.Cantidad, d.Motivo,
        d.Solucion, d.ReingresarStock, d.Monto, d.Situacion, d.Fecha, d.ResueltaEn, d.CreditoAplicado,
        d.Solucion == SolucionDevolucion.NotaCredito && d.Situacion == EstadoDevolucion.Aprobada
            ? d.Monto - d.CreditoAplicado : 0, d.RowVersion);

    public async Task<Pagina<DevolucionDto>> Handle(ListarDevoluciones f, CancellationToken ct)
    {
        f.Validar("fecha", "monto", "estado", "cantidad");
        var rango = f.Fechas(reloj.GetUtcNow().UtcDateTime);
        var q = db.Leer<Devolucion>(f.Archivados).Where(d => d.Fecha >= rango.Inicio && d.Fecha < rango.Fin);
        if (f.Archivados) q = q.Where(d => d.Estado == EstadoRegistro.Archivado);
        if (f.Estado != null) q = q.Where(d => d.Situacion == f.Estado);
        if (f.VentaId != null) q = q.Where(d => d.VentaId == f.VentaId);
        if (f.PedidoId != null) q = q.Where(d => d.PedidoId == f.PedidoId);
        if (f.ProductoId != null) q = q.Where(d => d.ProductoId == f.ProductoId);
        if (f.Texto.Length > 0) q = q.Where(d => d.Motivo.Contains(f.Texto));
        var orden = f.SortBy switch
        {
            "monto" => f.Orden(q, d => (double)d.Monto),
            "estado" => f.Orden(q, d => d.Situacion),
            "cantidad" => f.Orden(q, d => d.Cantidad),
            _ => f.Orden(q, d => d.Fecha, true)
        };
        var items = await db.Listar(f.Corte(orden), ct);
        return f.Resultado(items.Select(Ver).ToList(), await db.Contar(q, ct));
    }

    public async Task<DevolucionDto> Handle(VerDevolucion r, CancellationToken ct) =>
        Ver(await db.Exigir(db.Leer<Devolucion>().Where(d => d.Id == r.Id), ct));

    internal static async Task ValidarCantidad(IDatos db, Venta venta, Devolucion d, CancellationToken ct)
    {
        if (venta.Situacion == EstadoVenta.Anulada) throw new ErrorApi(409, "La venta está anulada.");
        var linea = await db.Primero(db.Leer<VentaDetalle>().Where(x => x.VentaId == venta.Id && x.ProductoId == d.ProductoId), ct)
            ?? throw ErrorApi.CampoInvalido("productoId", "El producto no pertenece a la venta.");
        var previas = await db.Listar(db.Leer<Devolucion>(true).Where(x => x.VentaId == venta.Id && x.ProductoId == d.ProductoId &&
            x.Id != d.Id && (x.Situacion == EstadoDevolucion.Aprobada ||
                (x.Estado != EstadoRegistro.Archivado && x.Situacion != EstadoDevolucion.Rechazada))), ct);
        var reservado = previas.Sum(x => x.Cantidad);
        Exigir(d.Cantidad > 0 && d.Cantidad <= linea.Cantidad - reservado, "cantidad", "La cantidad supera las unidades disponibles para devolver.");
        var aprobadas = previas.Where(x => x.Situacion == EstadoDevolucion.Aprobada).ToList();
        d.Monto = CalculoVenta.Redondear(linea.Total * (aprobadas.Sum(x => x.Cantidad) + d.Cantidad) / linea.Cantidad)
            - aprobadas.Sum(x => x.Monto);
    }

    private async Task<Devolucion> Pendiente(Guid id, CancellationToken ct)
    {
        var d = await db.Exigir(db.Consultar<Devolucion>().Where(x => x.Id == id), ct);
        if (d.Situacion is EstadoDevolucion.Aprobada or EstadoDevolucion.Rechazada)
            throw new ErrorApi(409, "Esta devolución ya se resolvió.");
        return d;
    }

    public async Task<DevolucionDto> Handle(GuardarDevolucion r, CancellationToken ct)
    {
        var datos = r.Datos;
        Exigir(!string.IsNullOrWhiteSpace(datos.Motivo) && datos.Motivo.Length <= 240, "motivo", "Indica el motivo (máximo 240 caracteres).");
        var d = r.Id.HasValue ? await Pendiente(r.Id.Value, ct) : new Devolucion
        {
            VentaId = datos.VentaId,
            ProductoId = datos.ProductoId,
            Motivo = datos.Motivo,
            Fecha = reloj.GetUtcNow().UtcDateTime
        };
        if (r.Id.HasValue)
        {
            d.VerificarVersion(datos.RowVersion);
            Exigir(d.VentaId == datos.VentaId && d.ProductoId == datos.ProductoId, "ventaId", "No se puede cambiar el documento o el producto.");
        }
        var venta = await db.Exigir(db.Consultar<Venta>().Where(v => v.Id == datos.VentaId), ct);
        d.Cantidad = datos.Cantidad;
        d.Motivo = datos.Motivo.Trim();
        d.Solucion = datos.Solucion;
        d.ReingresarStock = datos.ReingresarStock;
        d.Situacion = datos.EnRevision ? EstadoDevolucion.EnRevision : EstadoDevolucion.Pendiente;
        await ValidarCantidad(db, venta, d, ct);
        db.MarcarCambio(venta);
        if (!r.Id.HasValue) db.Agregar(d);
        await db.Guardar(ct);
        return Ver(d);
    }

    public async Task<DevolucionDto> Handle(ResolverDevolucion r, CancellationToken ct)
    {
        var d = await Pendiente(r.Id, ct);
        d.VersionSiEnviada(r.Datos?.RowVersion);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (r.Aprobar)
        {
            Guid? pedidoOrigen = d.PedidoId;
            if (d.VentaId is Guid id)
            {
                var venta = await db.Exigir(db.Consultar<Venta>().Where(v => v.Id == id), ct);
                await ValidarCantidad(db, venta, d, ct);
                db.MarcarCambio(venta);
                pedidoOrigen = venta.PedidoId;
                if (d.Solucion == SolucionDevolucion.NotaCredito)
                {
                    d.CreditoAplicado = Math.Min(venta.SaldoPendiente, d.Monto);
                    venta.SaldoPendiente -= d.CreditoAplicado;
                    if (venta.SaldoPendiente == 0) venta.Situacion = EstadoVenta.Pagada;
                }
                if (d.ReingresarStock || d.Solucion == SolucionDevolucion.Cambio)
                {
                    var producto = await db.Exigir(db.ConArchivados<Producto>().Where(p => p.Id == d.ProductoId), ct);
                    db.MarcarCambio(producto);
                    if (d.ReingresarStock)
                        db.Stock(producto, d.Cantidad, TipoMovimientoInventario.DevolucionCliente, ahora, devolucion: d.Id);
                    if (d.Solucion == SolucionDevolucion.Cambio)
                        db.Stock(producto, -d.Cantidad, TipoMovimientoInventario.SalidaCambio, ahora, devolucion: d.Id);
                }
            }
            if (d.Solucion == SolucionDevolucion.Reembolso && d.Monto > 0)
            {
                var pagos = (await Cobros.Historial(db, d.VentaId, pedidoOrigen, ct)).Where(p => p.AnuladoEn == null).ToList();
                var devuelto = await db.Sumar(db.Leer<Devolucion>(true).Where(x =>
                    ((d.VentaId != null && x.VentaId == d.VentaId) || (d.PedidoId != null && x.PedidoId == d.PedidoId)) &&
                    x.Situacion == EstadoDevolucion.Aprobada && x.Solucion == SolucionDevolucion.Reembolso).Select(x => x.Monto), ct);
                Exigir(d.Monto <= pagos.Sum(p => p.Monto) - devuelto, "monto", "No se puede reembolsar más de lo cobrado.");
                var cuentas = pagos.Select(p => p.CuentaId).Distinct().ToList();
                var cuentaId = r.Datos?.CuentaId ?? (cuentas.Count == 1 ? cuentas[0] : (Guid?)null);
                var cuenta = await db.CuentaComercial(cuentaId, ct);
                await Operaciones.Egreso(db, cuenta, d.Monto, ahora, $"Reembolso {d.Id}", ct, devolucionId: d.Id);
            }
        }
        d.Situacion = r.Aprobar ? EstadoDevolucion.Aprobada : EstadoDevolucion.Rechazada;
        d.ResueltaEn = ahora;
        await db.Guardar(ct);
        return Ver(d);
    }
}
