using Gestion360.Domain;
using MediatR;

namespace Gestion360.Application.Configuracion;

public sealed record ResumenEspacios : IRequest<EspaciosDto>;
public sealed record ResumenNegocioDto(decimal Saldo, decimal VentasMes, int PedidosPendientes, int StockBajo);
public sealed record ResumenPersonalDto(decimal Saldo, decimal IngresosMes, decimal GastosMes, decimal BalanceMes);
public sealed record EspaciosDto(ResumenNegocioDto Negocio, ResumenPersonalDto Personal);

public sealed class Espacios(IDatos db, TimeProvider reloj) : IRequestHandler<ResumenEspacios, EspaciosDto>
{
    public async Task<EspaciosDto> Handle(ResumenEspacios request, CancellationToken ct)
    {
        var lima = TimeZoneInfo.FindSystemTimeZoneById("America/Lima");
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var local = TimeZoneInfo.ConvertTimeFromUtc(ahora, lima);
        var desde = TimeZoneInfo.ConvertTimeToUtc(new DateTime(local.Year, local.Month, 1), lima);
        var cuentas = db.Consultar<Cuenta>();
        var ventas = db.Consultar<Venta>().Where(v => v.Situacion != EstadoVenta.Anulada && v.Fecha >= desde && v.Fecha <= ahora);
        var pendientes = db.Consultar<Pedido>().Where(p => p.Situacion != EstadoPedido.Cancelado && p.Situacion != EstadoPedido.Entregado);
        var pocos = db.Consultar<Producto>().Where(p => p.Estado == EstadoRegistro.Activo && p.Stock <= p.StockMinimo);
        var negocio = new ResumenNegocioDto(
            await db.Sumar(cuentas.Where(c => c.Espacio == Espacio.Negocio).Select(c => c.Saldo), ct),
            await db.Sumar(ventas.Select(v => v.Total), ct), await db.Contar(pendientes, ct), await db.Contar(pocos, ct));

        var movimientos = db.Consultar<MovimientoFinanciero>().Where(m => m.Espacio == Espacio.Personal &&
            m.Fecha >= desde && m.Fecha <= ahora && m.AnuladoEn == null &&
            m.Origen != OrigenMovimiento.Transferencia && m.Origen != OrigenMovimiento.Anulacion);
        var ingresos = await db.Sumar(movimientos.Where(m => m.Tipo == TipoMovimiento.Ingreso).Select(m => m.Monto), ct);
        var gastos = await db.Sumar(movimientos.Where(m => m.Tipo == TipoMovimiento.Egreso).Select(m => m.Monto), ct);
        var saldo = await db.Sumar(cuentas.Where(c => c.Espacio == Espacio.Personal).Select(c => c.Saldo), ct);
        return new EspaciosDto(negocio, new ResumenPersonalDto(saldo, ingresos, gastos, ingresos - gastos));
    }
}
