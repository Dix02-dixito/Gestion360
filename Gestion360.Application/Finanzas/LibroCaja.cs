using Gestion360.Application.Comercio;
using Gestion360.Domain;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Finanzas;

internal static class LibroCaja
{
    public static DateTime Fecha(DateTimeOffset? fecha, DateTime ahora)
    {
        var utc = fecha?.UtcDateTime ?? ahora;
        Exigir(utc.Year is >= 2 and <= 9998 && utc <= ahora, "fecha", "La fecha debe ser válida y no puede ser futura.");
        return utc;
    }

    public static async Task ValidarBaja(IDatos db, RegistroUsuario registro, CancellationToken ct)
    {
        if (registro is Cuenta { Espacio: Espacio.Personal } cuenta &&
            (await db.Contar(db.Leer<IngresoPersonal>().Where(i => i.CuentaId == cuenta.Id && i.ProximaEjecucion != null && i.Estado == EstadoRegistro.Activo), ct) > 0 ||
             await db.Contar(db.Leer<GastoPersonal>().Where(g => g.CuentaId == cuenta.Id && g.ProximaEjecucion != null && g.Estado == EstadoRegistro.Activo), ct) > 0))
            throw new ErrorApi(409, "Hay ingresos o gastos personales programados en esta cuenta.");
        var activos = db.Leer<MovimientoFinanciero>().Where(x => x.Recurrente && x.AnuladoEn == null && x.ProximaEjecucion != null);
        if (await db.Contar(registro is Cuenta ? activos.Where(x => x.CuentaId == registro.Id)
            : activos.Where(x => x.CategoriaFinancieraId == registro.Id), ct) > 0)
            throw new ErrorApi(409, "Detén primero las recurrencias activas del registro.");
    }

    public static async Task<Guid?> CategoriaAutomatica(IDatos db, TipoMovimiento tipo, string nombre, CancellationToken ct)
    {
        var categoria = await db.Primero(db.Leer<CategoriaFinanciera>().Where(c => c.Estado == EstadoRegistro.Activo &&
            c.Tipo == tipo && c.Nombre == nombre), ct);
        return categoria?.Id;
    }

    public static void Aplicar(Cuenta cuenta, TipoMovimiento tipo, decimal monto)
    {
        Importe(monto, "monto");
        Exigir(tipo != TipoMovimiento.Egreso || cuenta.Saldo >= monto, "monto", "La cuenta tiene saldo insuficiente.");
        if (tipo == TipoMovimiento.Ingreso) Importe(cuenta.Saldo + monto, "monto");
        cuenta.AplicarMonto(tipo, monto);
    }

    public static MovimientoFinanciero Asentar(IDatos db, Cuenta cuenta, TipoMovimiento tipo, decimal monto,
        string descripcion, DateTime fecha, OrigenMovimiento origen, Guid? categoria = null, Guid? comprobante = null,
        Guid? original = null, DateTime? siguiente = null, Guid? transferencia = null)
    {
        var movimiento = new MovimientoFinanciero
        {
            Tipo = tipo,
            CuentaId = cuenta.Id,
            Espacio = cuenta.Espacio,
            Descripcion = descripcion,
            Monto = monto,
            Fecha = fecha,
            SaldoResultante = cuenta.Saldo,
            Origen = origen,
            CategoriaFinancieraId = categoria,
            MovimientoOrigenId = original,
            ComprobanteId = comprobante,
            TransferenciaId = transferencia,
            Recurrente = siguiente.HasValue,
            ProximaEjecucion = siguiente
        };
        db.Agregar(movimiento);
        return movimiento;
    }
}
