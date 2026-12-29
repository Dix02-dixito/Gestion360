using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Finanzas;

public sealed record ResumenCaja(Guid? CuentaId, DateOnly? Desde, DateOnly? Hasta, string? Periodo) : IRequest<ResumenCajaDto>;
public sealed record SaldoCajaDto(Guid CuentaId, string Nombre, decimal SaldoInicial, decimal SaldoFinal, decimal SaldoActual);
public sealed record FlujoDiarioDto(DateOnly Fecha, decimal Ingresos, decimal Egresos, decimal TransferenciasRecibidas,
    decimal TransferenciasEnviadas, decimal AjustesAnulacion, decimal FlujoNeto, decimal SaldoFinal);
public sealed record ResumenCajaDto(DateTime Desde, DateTime HastaExclusivo, decimal SaldoInicial, decimal Ingresos,
    decimal Egresos, decimal TransferenciasRecibidas, decimal TransferenciasEnviadas, decimal AjustesAnulacion,
    decimal FlujoNeto, decimal SaldoFinal, List<SaldoCajaDto> Cuentas, List<FlujoDiarioDto> FlujoDiario);
public sealed record CerrarCaja(Guid CuentaId, decimal? Contado, string? Observacion = null, byte[]? RowVersion = null)
    : IRequest<CierreDto>, ITransaccional;
public sealed record CierreDto(Guid Id, Guid CuentaId, string Cuenta, DateTime Fecha, decimal Esperado, decimal Contado,
    decimal Diferencia, string? Observacion, byte[] RowVersion);
public sealed record ListarCierres : FiltrosFecha, IRequest<Pagina<CierreDto>>
{
    public Guid? CuentaId { get; init; }
}

internal static class Periodos
{
    public static Intervalo Informe(DateTime ahora, string? periodo, DateOnly? desde, DateOnly? hasta, string predeterminado)
    {
        if (desde == null && hasta == null) return Intervalo.Crear(ahora, periodo ?? predeterminado, null, null);
        var fin = hasta ?? DateOnly.FromDateTime(Intervalo.Local(ahora));
        return Intervalo.Crear(ahora, periodo, desde ?? new DateOnly(fin.Year, fin.Month, 1), fin);
    }
}

public sealed class Caja(IDatos db, TimeProvider reloj) : IRequestHandler<ResumenCaja, ResumenCajaDto>,
    IRequestHandler<CerrarCaja, CierreDto>, IRequestHandler<ListarCierres, Pagina<CierreDto>>
{
    public async Task<ResumenCajaDto> Handle(ResumenCaja r, CancellationToken ct)
    {
        var rango = Periodos.Informe(reloj.GetUtcNow().UtcDateTime, r.Periodo, r.Desde, r.Hasta, "mes-actual");
        var cuentas = db.Leer<Cuenta>(true).Where(x => x.Espacio == Espacio.Negocio);
        var libro = db.Leer<MovimientoFinanciero>().Where(m => m.Espacio == Espacio.Negocio && m.Fecha >= rango.Inicio);
        if (r.CuentaId.HasValue)
        {
            cuentas = cuentas.Where(x => x.Id == r.CuentaId);
            libro = libro.Where(m => m.CuentaId == r.CuentaId);
        }
        var saldos = await db.Listar(cuentas.OrderBy(c => c.Nombre).Select(c => new { c.Id, c.Nombre, c.Saldo, c.Estado }), ct);
        if (r.CuentaId.HasValue && saldos.Count == 0) throw ErrorApi.NoExiste();
        var posteriores = (await db.Listar(libro.Where(m => m.Fecha >= rango.Fin).GroupBy(m => m.CuentaId)
            .Select(g => new { Id = g.Key, Neto = g.Sum(m => m.Tipo == TipoMovimiento.Ingreso ? m.Monto : -m.Monto) }), ct))
            .ToDictionary(x => x.Id, x => x.Neto);
        var movimientos = await db.Listar(libro.Where(m => m.Fecha < rango.Fin).Select(m => new
        {
            m.CuentaId,
            m.Fecha,
            m.Tipo,
            m.Origen,
            m.Monto,
            Anulacion = m.AnuladoEn != null || m.Origen == OrigenMovimiento.Anulacion,
            Neto = m.Tipo == TipoMovimiento.Ingreso ? m.Monto : -m.Monto
        }), ct);
        var cambios = movimientos.GroupBy(m => m.CuentaId).ToDictionary(g => g.Key, g => g.Sum(m => m.Neto));
        var detalle = saldos.Where(c => c.Estado != EstadoRegistro.Archivado || r.CuentaId.HasValue ||
            cambios.ContainsKey(c.Id) || posteriores.GetValueOrDefault(c.Id) != 0).Select(c =>
        {
            var final = c.Saldo - posteriores.GetValueOrDefault(c.Id);
            return new SaldoCajaDto(c.Id, c.Nombre, final - cambios.GetValueOrDefault(c.Id), final, c.Saldo);
        }).ToList();
        var inicial = detalle.Sum(x => x.SaldoInicial);
        decimal acumulado = inicial;
        var diario = new List<FlujoDiarioDto>();
        foreach (var dia in movimientos.GroupBy(m => DateOnly.FromDateTime(Intervalo.Local(m.Fecha))).OrderBy(g => g.Key))
        {
            decimal Sumar(TipoMovimiento tipo, bool transferencia) => dia.Where(m => !m.Anulacion && m.Tipo == tipo &&
                (m.Origen == OrigenMovimiento.Transferencia) == transferencia).Sum(m => m.Monto);
            var neto = dia.Sum(m => m.Neto);
            acumulado += neto;
            diario.Add(new(dia.Key, Sumar(TipoMovimiento.Ingreso, false), Sumar(TipoMovimiento.Egreso, false),
                Sumar(TipoMovimiento.Ingreso, true), Sumar(TipoMovimiento.Egreso, true),
                dia.Where(m => m.Anulacion).Sum(m => m.Neto), neto, acumulado));
        }
        return new(rango.Inicio, rango.Fin, inicial, diario.Sum(d => d.Ingresos), diario.Sum(d => d.Egresos),
            diario.Sum(d => d.TransferenciasRecibidas), diario.Sum(d => d.TransferenciasEnviadas),
            diario.Sum(d => d.AjustesAnulacion), acumulado - inicial, acumulado, detalle, diario);
    }

    public async Task<CierreDto> Handle(CerrarCaja r, CancellationToken ct)
    {
        var contado = r.Contado ?? throw ErrorApi.CampoInvalido("contado", "Indica el monto contado.");
        Importe(contado, "contado", true);
        Exigir(r.Observacion?.Length is not > 240, "observacion", "Usa hasta 240 caracteres.");
        var cuenta = await db.CuentaComercial(r.CuentaId, ct);
        cuenta.VersionSiEnviada(r.RowVersion);
        db.MarcarCambio(cuenta);
        var cierre = new CierreCaja
        {
            CuentaId = cuenta.Id,
            Fecha = reloj.GetUtcNow().UtcDateTime,
            Esperado = cuenta.Saldo,
            Contado = contado,
            Observacion = r.Observacion?.Trim()
        };
        db.Agregar(cierre);
        await db.Guardar(ct);
        return new(cierre.Id, cuenta.Id, cuenta.Nombre, cierre.Fecha, cierre.Esperado, cierre.Contado,
            cierre.Diferencia, cierre.Observacion, cierre.RowVersion);
    }

    public async Task<Pagina<CierreDto>> Handle(ListarCierres f, CancellationToken ct)
    {
        f.Validar("fecha", "esperado", "contado", "diferencia");
        var rango = f.Fechas(reloj.GetUtcNow().UtcDateTime);
        var cuentas = db.Leer<Cuenta>(true);
        var q = db.Leer<CierreCaja>().Where(c => c.Fecha >= rango.Inicio && c.Fecha < rango.Fin);
        if (f.CuentaId.HasValue) q = q.Where(x => x.CuentaId == f.CuentaId);
        if (f.Texto.Length > 0) q = q.Where(x => x.Observacion != null && x.Observacion.Contains(f.Texto) ||
            cuentas.Any(c => c.Id == x.CuentaId && c.Nombre.Contains(f.Texto)));
        var orden = f.SortBy switch
        {
            "esperado" => f.Orden(q, c => (double)c.Esperado),
            "contado" => f.Orden(q, c => (double)c.Contado),
            "diferencia" => f.Orden(q, c => (double)(c.Contado - c.Esperado)),
            _ => f.Orden(q, c => c.Fecha, true)
        };
        var items = await db.Listar(f.Corte(orden).Select(c => new CierreDto(c.Id, c.CuentaId,
            cuentas.Where(a => a.Id == c.CuentaId).Select(a => a.Nombre).First(), c.Fecha,
            c.Esperado, c.Contado, c.Contado - c.Esperado, c.Observacion, c.RowVersion)), ct);
        return f.Resultado(items, await db.Contar(q, ct));
    }
}
