using Gestion360.Application.Exportaciones;
using Gestion360.Application.Finanzas;
using Gestion360.Application.Comercio;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Abastecimiento;

public enum EstadoPorPagar { Pendiente, Vencida, Pagado }
public sealed record ListarPorPagar : FiltrosFecha, IRequest<PorPagarDto>
{
    public Guid? ProveedorId { get; init; }
    public EstadoPorPagar? Estado { get; init; }
}
public sealed record CuentaPorPagarDto(Guid Id, Guid CompraId, string Comprobante, Guid ProveedorId,
    string Proveedor, DateTime Vencimiento, decimal Total, decimal SaldoPendiente, EstadoPorPagar Estado,
    DateTime? PagadaEn, byte[] RowVersion);
public sealed record KpisPorPagar(decimal PorPagar, decimal Vencido, decimal ProximosSieteDias, decimal PagadoMes);
public sealed record PorPagarDto(List<CuentaPorPagarDto> Items, int Page, int PageSize, int TotalItems, int TotalPages, KpisPorPagar Kpis) : IPaginaInforme<CuentaPorPagarDto>;
public sealed record PagarProveedor(Guid CuentaPorPagarId, Guid CuentaId, decimal Monto, byte[]? RowVersion = null)
    : IRequest<PagoProveedorDto>, ITransaccional;
public sealed record PagoProveedorDto(Guid Id, Guid CuentaPorPagarId, Guid CuentaId, DateTime Fecha,
    decimal Monto, DateTime? AnuladoEn);

public sealed class PagosProveedor(IDatos db, TimeProvider reloj) : IRequestHandler<ListarPorPagar, PorPagarDto>,
    IRequestHandler<PagarProveedor, PagoProveedorDto>
{
    public async Task<PorPagarDto> Handle(ListarPorPagar f, CancellationToken ct)
    {
        f.Validar("vencimiento", "saldoPendiente", "total", "fecha");
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var hoy = Intervalo.Utc(Intervalo.Local(ahora).Date);
        var limite = hoy.AddDays(7);
        var mes = Intervalo.Crear(ahora, "mes-actual", null, null);
        var rango = f.Fechas(ahora);
        var compras = db.Leer<Compra>().Where(c => c.Situacion == EstadoCompra.Registrada);
        if (f.ProveedorId.HasValue) compras = compras.Where(c => c.ProveedorId == f.ProveedorId);
        if (f.Texto.Length > 0) compras = compras.Where(c => c.Comprobante.Contains(f.Texto) || c.NombreProveedor!.Contains(f.Texto));
        var q = db.Leer<CuentaPorPagar>().Where(d => d.Estado == EstadoRegistro.Activo &&
            d.Vencimiento >= rango.Inicio && d.Vencimiento < rango.Fin && compras.Any(c => c.Id == d.CompraId));
        q = f.Estado switch
        {
            EstadoPorPagar.Pendiente => q.Where(d => d.SaldoPendiente > 0 && d.Vencimiento >= hoy),
            EstadoPorPagar.Vencida => q.Where(d => d.SaldoPendiente > 0 && d.Vencimiento < hoy),
            EstadoPorPagar.Pagado => q.Where(d => d.SaldoPendiente == 0),
            _ => q
        };
        var pagos = db.Leer<PagoProveedor>().Where(p => p.AnuladoEn == null && p.Fecha >= mes.Inicio &&
            p.Fecha < mes.Fin && q.Any(d => d.Id == p.CuentaPorPagarId));
        var kpis = new KpisPorPagar(await db.Sumar(q.Select(x => x.SaldoPendiente), ct),
            await db.Sumar(q.Where(x => x.Vencimiento < hoy).Select(x => x.SaldoPendiente), ct),
            await db.Sumar(q.Where(x => x.Vencimiento >= hoy && x.Vencimiento < limite).Select(x => x.SaldoPendiente), ct),
            await db.Sumar(pagos.Select(x => x.Monto), ct));
        var orden = f.SortBy switch
        {
            "total" => f.Orden(q, d => (double)d.Total),
            "saldoPendiente" => f.Orden(q, d => (double)d.SaldoPendiente),
            "fecha" => f.Orden(q, d => compras.Where(c => c.Id == d.CompraId).Select(c => c.Fecha).First(), true),
            _ => f.Orden(q, d => d.Vencimiento)
        };
        var items = await db.Listar(f.Corte(orden).Select(d => new
        {
            Deuda = d,
            Compra = compras.First(c => c.Id == d.CompraId)
        }), ct);
        var pagina = f.Resultado(items.Select(x => new CuentaPorPagarDto(x.Deuda.Id, x.Compra.Id, x.Compra.Comprobante,
            x.Compra.ProveedorId, x.Compra.NombreProveedor!, x.Deuda.Vencimiento, x.Deuda.Total, x.Deuda.SaldoPendiente,
            x.Deuda.SaldoPendiente == 0 ? EstadoPorPagar.Pagado : x.Deuda.Vencimiento < hoy ? EstadoPorPagar.Vencida : EstadoPorPagar.Pendiente,
            x.Deuda.PagadaEn, x.Deuda.RowVersion)).ToList(), await db.Contar(q, ct));
        return new(pagina.Items, pagina.Page, pagina.PageSize, pagina.TotalItems, pagina.TotalPages, kpis);
    }

    public async Task<PagoProveedorDto> Handle(PagarProveedor r, CancellationToken ct)
    {
        Importe(r.Monto, "monto");
        var d = await db.Exigir(db.Consultar<CuentaPorPagar>().Where(x => x.Id == r.CuentaPorPagarId), ct);
        d.VersionSiEnviada(r.RowVersion);
        if (d.Estado != EstadoRegistro.Activo || d.SaldoPendiente == 0) throw new ErrorApi(409, "La deuda está cerrada.");
        Exigir(r.Monto <= d.SaldoPendiente, "monto", "El pago supera el saldo pendiente.");
        var c = await db.Exigir(db.Consultar<Compra>().Where(c => c.Id == d.CompraId && c.Situacion == EstadoCompra.Registrada), ct);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var pago = new PagoProveedor { CuentaPorPagarId = d.Id, CuentaId = r.CuentaId, Monto = r.Monto, Fecha = ahora };
        d.AplicarPago(r.Monto, ahora);
        db.Agregar(pago);
        await Egreso(db, r.CuentaId, r.Monto, ahora, c, pago, ct);
        await db.Guardar(ct);
        return new(pago.Id, d.Id, r.CuentaId, pago.Fecha, pago.Monto, null);
    }

    internal static async Task Egreso(IDatos db, Guid cuentaId, decimal monto, DateTime fecha,
        Compra compra, PagoProveedor? pago, CancellationToken ct)
    {
        var cuenta = await db.CuentaComercial(cuentaId, ct);
        Exigir(cuenta.Saldo >= monto, "cuentaId", "La cuenta no tiene saldo suficiente.");
        cuenta.AplicarMonto(TipoMovimiento.Egreso, monto);
        var categoria = await LibroCaja.CategoriaAutomatica(db, TipoMovimiento.Egreso, "Compras", ct);
        db.Agregar(new MovimientoFinanciero
        {
            CuentaId = cuenta.Id,
            Espacio = Espacio.Negocio,
            Tipo = TipoMovimiento.Egreso,
            Fecha = fecha,
            Origen = pago == null ? OrigenMovimiento.Compra : OrigenMovimiento.PagoProveedor,
            CompraId = pago == null ? compra.Id : null,
            PagoProveedorId = pago?.Id,
            Monto = monto,
            CategoriaFinancieraId = categoria,
            SaldoResultante = cuenta.Saldo,
            Descripcion = $"Pago de {compra.Comprobante}"
        });
    }

    internal static async Task Revertir(IDatos db, Compra compra, PagoProveedor? pago, DateTime ahora, CancellationToken ct)
    {
        var q = db.Consultar<MovimientoFinanciero>().Where(m => m.Tipo == TipoMovimiento.Egreso && m.AnuladoEn == null);
        var egreso = await db.Primero(pago == null ? q.Where(m => m.CompraId == compra.Id) : q.Where(m => m.PagoProveedorId == pago.Id), ct)
            ?? throw new ErrorApi(409, "No hay un egreso vigente para revertir.");
        var cuenta = await db.CuentaComercial(egreso.CuentaId, ct);
        Importe(cuenta.Saldo + egreso.Monto, "cuentaId");
        cuenta.AplicarMonto(TipoMovimiento.Ingreso, egreso.Monto);
        egreso.AnuladoEn = ahora;
        db.Agregar(new MovimientoFinanciero
        {
            CuentaId = cuenta.Id,
            Espacio = Espacio.Negocio,
            Tipo = TipoMovimiento.Ingreso,
            Origen = OrigenMovimiento.Anulacion,
            Fecha = ahora,
            MovimientoOrigenId = egreso.Id,
            SaldoResultante = cuenta.Saldo,
            Monto = egreso.Monto,
            Descripcion = $"Anulación de {compra.Comprobante}"
        });
    }
}
