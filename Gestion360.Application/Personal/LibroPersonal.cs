using Gestion360.Application.Comercio;
using Gestion360.Application.Finanzas;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Personal;

internal static class LibroPersonal
{
    public static DateTime FechaInicial(DateTimeOffset? fecha, int? dia, DateTime? anterior, DateTime ahora)
    {
        Exigir(dia is null or >= 1 and <= 31, "dia", "Indica un día entre 1 y 31.");
        if (fecha.HasValue)
        {
            Exigir(fecha.Value.Year is >= 2 and <= 9998, "fecha", "Fecha fuera del intervalo válido.");
            return fecha.Value.UtcDateTime;
        }
        if (anterior.HasValue) return anterior.Value;
        if (!dia.HasValue) return ahora;
        var mes = MesPersonal.De(Intervalo.Local(ahora));
        return Intervalo.Utc(mes.Inicio.AddDays(Math.Min(DateTime.DaysInMonth(mes.Anio, mes.Mes), dia.Value) - 1));
    }

    public static DateTime? Programar(DateTime fecha, Frecuencia frecuencia, int? dia, DateTime ahora, Guid? origen)
    {
        if (origen.HasValue) return null;
        if (fecha > ahora) return fecha;
        return ReglasPersonales.Proxima(fecha, dia ?? Intervalo.Local(fecha).Day, frecuencia);
    }

    // El asiento sustituido se conserva con su contrapartida dentro de la misma transacción.
    public static async Task Sincronizar(IDatos db, RegistroUsuario entidad, DateTime ahora, CancellationToken ct)
    {
        var ingreso = entidad as IngresoPersonal;
        var gasto = entidad as GastoPersonal;
        var tipo = ingreso != null ? TipoMovimiento.Ingreso : TipoMovimiento.Egreso;
        var cuentaId = ingreso?.CuentaId ?? gasto!.CuentaId;
        var categoriaId = ingreso?.CategoriaPersonalId ?? gasto?.CategoriaPersonalId;
        var descripcion = ingreso?.Nombre ?? gasto!.Descripcion;
        var monto = ingreso?.Monto ?? gasto!.Monto;
        var fecha = ingreso?.Fecha ?? gasto!.Fecha;
        var vigentes = db.Consultar<MovimientoFinanciero>().Where(m => m.Espacio == Espacio.Personal && m.AnuladoEn == null);
        var original = await db.Primero(ingreso != null ? vigentes.Where(m => m.IngresoPersonalId == entidad.Id)
            : vigentes.Where(m => m.GastoPersonalId == entidad.Id), ct);
        var vigente = entidad.Estado != EstadoRegistro.Archivado;
        var aplicar = vigente && fecha <= ahora;
        Cuenta? destino = null;
        if (vigente)
        {
            destino = await db.CuentaPersonal(cuentaId, ct);
            await db.ValidarCategoria(categoriaId, ingreso != null ? TipoCategoriaPersonal.Ingreso : TipoCategoriaPersonal.Gasto, ct);
            if (!aplicar) db.MarcarCambio(destino);
        }
        var sinCambios = aplicar && original?.CuentaId == cuentaId && original.Monto == monto &&
            original.Fecha == fecha && original.CategoriaPersonalId == categoriaId && original.Descripcion == descripcion;
        if (sinCambios) return;

        // Al restaurar una operación que venció archivada, el primer cargo ya se aplica aquí.
        if (aplicar && ingreso?.ProximaEjecucion == fecha)
            ingreso.ProximaEjecucion = ReglasPersonales.Proxima(fecha, ingreso.DiaCobro ?? Intervalo.Local(fecha).Day, ingreso.Frecuencia);
        if (aplicar && gasto?.ProximaEjecucion == fecha)
            gasto.ProximaEjecucion = ReglasPersonales.Proxima(fecha, gasto.DiaPago ?? Intervalo.Local(fecha).Day, gasto.Frecuencia);

        decimal? saldoTrasAbono = null;
        if (original != null)
        {
            var cuenta = await db.CuentaPersonal(original.CuentaId, ct);
            var inverso = tipo == TipoMovimiento.Ingreso ? TipoMovimiento.Egreso : TipoMovimiento.Ingreso;
            // Si ya se gastó parte del ingreso, la corrección se valida sobre el saldo neto.
            if (aplicar && cuenta.Id == destino!.Id && tipo == TipoMovimiento.Ingreso && cuenta.Saldo < original.Monto)
            {
                LibroCaja.Aplicar(cuenta, tipo, monto);
                saldoTrasAbono = cuenta.Saldo;
            }
            LibroCaja.Aplicar(cuenta, inverso, original.Monto);
            original.AnuladoEn = ahora;
            LibroCaja.Asentar(db, cuenta, inverso, original.Monto, $"Anulación de {original.Id}", ahora,
                OrigenMovimiento.Anulacion, original: original.Id);
            await db.Guardar(ct);
        }
        if (!aplicar) return;
        if (saldoTrasAbono == null) LibroCaja.Aplicar(destino!, tipo, monto);
        db.Agregar(new MovimientoFinanciero
        {
            CuentaId = cuentaId,
            CategoriaPersonalId = categoriaId,
            Espacio = Espacio.Personal,
            Tipo = tipo,
            Origen = ingreso != null ? OrigenMovimiento.IngresoPersonal : OrigenMovimiento.GastoPersonal,
            IngresoPersonalId = ingreso?.Id,
            GastoPersonalId = gasto?.Id,
            Descripcion = descripcion,
            Monto = monto,
            Fecha = fecha,
            SaldoResultante = saldoTrasAbono ?? destino!.Saldo
        });
    }
}

public sealed record EjecutarPagoPersonal(TipoMovimiento Tipo, Guid Id, DateTime VencimientoUtc) : IRequest<bool>, ITransaccional;

public sealed class PagosPersonales(IDatos db, TimeProvider reloj) : IRequestHandler<EjecutarPagoPersonal, bool>
{
    public async Task<bool> Handle(EjecutarPagoPersonal r, CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (r.VencimientoUtc > ahora) return false;
        RegistroUsuario operacion;
        if (r.Tipo == TipoMovimiento.Ingreso)
        {
            var x = await db.Primero(db.Consultar<IngresoPersonal>().Where(i => i.Id == r.Id &&
                i.Estado == EstadoRegistro.Activo && i.ProximaEjecucion == r.VencimientoUtc), ct);
            if (x?.ProximaEjecucion is not DateTime fecha) return false;
            x.ProximaEjecucion = ReglasPersonales.Proxima(fecha, x.DiaCobro ?? Intervalo.Local(x.Fecha).Day, x.Frecuencia);
            operacion = x;
            if (fecha != x.Fecha)
            {
                operacion = new IngresoPersonal
                {
                    OrigenId = x.Id,
                    Nombre = x.Nombre,
                    Tipo = x.Tipo,
                    Monto = x.Monto,
                    Fecha = fecha,
                    CuentaId = x.CuentaId,
                    CategoriaPersonalId = x.CategoriaPersonalId,
                    Frecuencia = Frecuencia.Unica
                };
                db.Agregar(operacion);
            }
        }
        else
        {
            var x = await db.Primero(db.Consultar<GastoPersonal>().Where(g => g.Id == r.Id &&
                g.Estado == EstadoRegistro.Activo && g.ProximaEjecucion == r.VencimientoUtc), ct);
            if (x?.ProximaEjecucion is not DateTime fecha) return false;
            x.ProximaEjecucion = ReglasPersonales.Proxima(fecha, x.DiaPago ?? Intervalo.Local(x.Fecha).Day, x.Frecuencia);
            operacion = x;
            if (fecha != x.Fecha)
            {
                operacion = new GastoPersonal
                {
                    OrigenId = x.Id,
                    Descripcion = x.Descripcion,
                    Tipo = x.Tipo,
                    Monto = x.Monto,
                    Fecha = fecha,
                    CuentaId = x.CuentaId,
                    CategoriaPersonalId = x.CategoriaPersonalId,
                    Frecuencia = Frecuencia.Unica
                };
                db.Agregar(operacion);
            }
        }
        await LibroPersonal.Sincronizar(db, operacion, ahora, ct);
        await db.Guardar(ct);
        return true;
    }
}
