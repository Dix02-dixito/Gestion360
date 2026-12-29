using FluentValidation;
using Gestion360.Application.Comercio;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Finanzas;

public sealed record RegistrarMovimiento(TipoMovimiento? Tipo, Guid CategoriaId, decimal Monto, string Descripcion,
    Guid CuentaId, DateTimeOffset? Fecha = null, Guid? ComprobanteId = null, bool Recurrente = false,
    byte[]? RowVersion = null) : IRequest<MovimientoDto>, ITransaccional;
public sealed record AnularMovimiento(Guid Id) : IRequest<MovimientoDto>, ITransaccional;
public sealed record DetenerRecurrencia(Guid Id) : IRequest<MovimientoDto>, ITransaccional;
public sealed record EjecutarRecurrencia(Guid Id, DateTime VencimientoUtc) : IRequest<bool>, ITransaccional;

public sealed class ValidadorMovimiento : AbstractValidator<RegistrarMovimiento>
{
    public ValidadorMovimiento()
    {
        RuleFor(x => x.Tipo).NotNull();
        RuleFor(x => x.CategoriaId).NotEmpty();
        RuleFor(x => x.CuentaId).NotEmpty();
        RuleFor(x => x.Descripcion).NotEmpty().MaximumLength(240);
        RuleFor(x => x.Monto).GreaterThan(0).PrecisionScale(18, 2, true);
    }
}

public sealed class OperacionesCaja(IDatos db, TimeProvider reloj) :
    IRequestHandler<RegistrarMovimiento, MovimientoDto>, IRequestHandler<AnularMovimiento, MovimientoDto>,
    IRequestHandler<DetenerRecurrencia, MovimientoDto>, IRequestHandler<EjecutarRecurrencia, bool>
{
    private static DateTime Siguiente(DateTime original, DateTime actual)
    {
        var inicio = Intervalo.Local(original);
        var fecha = Intervalo.Local(actual);
        var meses = (fecha.Year - inicio.Year) * 12 + fecha.Month - inicio.Month + 1;
        return Intervalo.Utc(inicio.AddMonths(meses));
    }

    public async Task<MovimientoDto> Handle(RegistrarMovimiento r, CancellationToken ct)
    {
        var fecha = LibroCaja.Fecha(r.Fecha, reloj.GetUtcNow().UtcDateTime);
        var cuenta = await db.CuentaComercial(r.CuentaId, ct);
        cuenta.VersionSiEnviada(r.RowVersion);
        var categoria = await db.Activo<CategoriaFinanciera>(r.CategoriaId, "categoriaId", ct);
        Exigir(categoria.Tipo == r.Tipo, "categoriaId", "La categoría no corresponde al tipo de movimiento.");
        if (r.ComprobanteId is Guid id)
        {
            var archivo = await db.Activo<Archivo>(id, "comprobanteId", ct);
            Exigir(archivo.Tipo == TipoArchivo.Comprobante, "comprobanteId", "Selecciona un comprobante válido.");
            Exigir(await db.Contar(db.Leer<Compra>(true).Where(c => c.AdjuntoId == id), ct) == 0,
                "comprobanteId", "Usa un comprobante independiente de la compra.");
        }
        db.MarcarCambio(categoria);
        LibroCaja.Aplicar(cuenta, categoria.Tipo, r.Monto);
        var movimiento = LibroCaja.Asentar(db, cuenta, categoria.Tipo, r.Monto, r.Descripcion.Trim(), fecha,
            OrigenMovimiento.Manual, categoria.Id, r.ComprobanteId, siguiente: r.Recurrente ? Siguiente(fecha, fecha) : null);
        await db.Guardar(ct);
        return await Movimientos.Ver(db, movimiento.Id, ct);
    }

    private Task<MovimientoFinanciero> Obtener(Guid id, CancellationToken ct) =>
        db.Exigir(db.Consultar<MovimientoFinanciero>().Where(m => m.Id == id && m.Espacio == Espacio.Negocio), ct);

    public async Task<MovimientoDto> Handle(DetenerRecurrencia r, CancellationToken ct)
    {
        var m = await Obtener(r.Id, ct);
        if (!m.Recurrente) throw new ErrorApi(409, "El movimiento no tiene una recurrencia activa.");
        m.Recurrente = false;
        m.ProximaEjecucion = null;
        await db.Guardar(ct);
        return await Movimientos.Ver(db, m.Id, ct);
    }

    public async Task<bool> Handle(EjecutarRecurrencia r, CancellationToken ct)
    {
        var m = await Obtener(r.Id, ct);
        if (!m.Recurrente || m.AnuladoEn != null || m.Origen != OrigenMovimiento.Manual ||
            m.ProximaEjecucion != r.VencimientoUtc || r.VencimientoUtc > reloj.GetUtcNow().UtcDateTime)
            return false;
        var categoria = await db.Activo<CategoriaFinanciera>(m.CategoriaFinancieraId!.Value, "categoriaId", ct);
        var cuenta = await db.CuentaComercial(m.CuentaId, ct);
        LibroCaja.Aplicar(cuenta, m.Tipo, m.Monto);
        var vencimiento = m.ProximaEjecucion.Value;
        LibroCaja.Asentar(db, cuenta, m.Tipo, m.Monto, m.Descripcion, vencimiento, OrigenMovimiento.Recurrente,
            categoria.Id, original: m.Id);
        m.ProximaEjecucion = Siguiente(m.Fecha, vencimiento);
        await db.Guardar(ct);
        return true;
    }

    public async Task<MovimientoDto> Handle(AnularMovimiento r, CancellationToken ct)
    {
        var m = await Obtener(r.Id, ct);
        if (m.AnuladoEn != null || m.Origen == OrigenMovimiento.Anulacion)
            throw new ErrorApi(409, "El movimiento ya fue anulado o es una reversión.");
        var ahora = reloj.GetUtcNow().UtcDateTime;
        switch (m.Origen)
        {
            case OrigenMovimiento.Manual:
            case OrigenMovimiento.Recurrente:
                await Revertir(m, ahora, ct);
                break;
            case OrigenMovimiento.Transferencia:
                var transferencia = await db.Exigir(db.Consultar<Transferencia>().Where(t => t.Id == m.TransferenciaId), ct);
                var par = await db.Listar(db.Consultar<MovimientoFinanciero>().Where(x =>
                    x.TransferenciaId == transferencia.Id && x.AnuladoEn == null), ct);
                if (transferencia.AnuladaEn != null || par.Count != 2 ||
                    !par.Any(x => x.CuentaId == transferencia.CuentaDestinoId && x.Tipo == TipoMovimiento.Ingreso) ||
                    !par.Any(x => x.CuentaId == transferencia.CuentaOrigenId && x.Tipo == TipoMovimiento.Egreso) ||
                    par.Any(x => x.Monto != transferencia.Monto))
                    throw new ErrorApi(409, "No se puede conciliar la transferencia.");
                foreach (var asiento in par) await Revertir(asiento, ahora, ct);
                transferencia.AnuladaEn = ahora;
                break;
            case OrigenMovimiento.PagoProveedor:
                var pago = await db.Exigir(db.Consultar<PagoProveedor>().Where(p => p.Id == m.PagoProveedorId), ct);
                var deuda = await db.Exigir(db.Consultar<CuentaPorPagar>().Where(d => d.Id == pago.CuentaPorPagarId), ct);
                var compra = await db.Exigir(db.Consultar<Compra>().Where(c => c.Id == deuda.CompraId), ct);
                if (pago.AnuladoEn != null || compra.Situacion != EstadoCompra.Registrada ||
                    deuda.Estado != EstadoRegistro.Activo || deuda.SaldoPendiente + pago.Monto > deuda.Total)
                    throw new ErrorApi(409, "No se puede reabrir esta cuenta por pagar.");
                var proveedor = await db.Activo<Proveedor>(compra.ProveedorId, "proveedorId", ct);
                db.MarcarCambio(proveedor);
                await Revertir(m, ahora, ct);
                pago.AnuladoEn = ahora;
                deuda.SaldoPendiente += pago.Monto;
                deuda.PagadaEn = null;
                break;
            default:
                throw new ErrorApi(409, "El movimiento pertenece a una venta, pedido, compra o devolución. Corrige el documento de origen para conservar el inventario y las deudas.");
        }
        await db.Guardar(ct);
        return await Movimientos.Ver(db, m.Id, ct);
    }

    private async Task Revertir(MovimientoFinanciero m, DateTime fecha, CancellationToken ct)
    {
        var cuenta = await db.Activo<Cuenta>(m.CuentaId, "cuentaId", ct);
        var inverso = m.Tipo == TipoMovimiento.Ingreso ? TipoMovimiento.Egreso : TipoMovimiento.Ingreso;
        LibroCaja.Aplicar(cuenta, inverso, m.Monto);
        m.AnuladoEn = fecha;
        m.Recurrente = false;
        m.ProximaEjecucion = null;
        LibroCaja.Asentar(db, cuenta, inverso, m.Monto, $"Anulación de {m.Id}", fecha, OrigenMovimiento.Anulacion, original: m.Id);
    }
}
