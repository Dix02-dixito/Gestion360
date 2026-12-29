using Gestion360.Application.Comercio;
using Gestion360.Domain;
using MediatR;

namespace Gestion360.Application.Personal;

public enum TipoEventoPersonal { Ingreso, Gasto, Recordatorio }
public enum EstadoEventoPersonal { Registrado, Previsto, Completado }
public sealed record CalendarioPersonal(int? Anio, int? Mes) : IRequest<CalendarioPersonalDto>;
public sealed record EventoPersonalDto(Guid Id, TipoEventoPersonal Tipo, string Titulo, DateTime Fecha, decimal? Monto,
    Guid? CuentaId, EstadoEventoPersonal Estado);
public sealed record DiaPersonalDto(DateOnly Dia, List<EventoPersonalDto> Eventos, decimal Ingresos, decimal Gastos);
public sealed record CalendarioPersonalDto(int Anio, int Mes, List<DiaPersonalDto> Dias, decimal Ingresos,
    decimal Gastos, decimal Balance, decimal IngresosPrevistos, decimal GastosPrevistos);

public sealed class Calendario(IDatos db, TimeProvider reloj) : IRequestHandler<CalendarioPersonal, CalendarioPersonalDto>
{
    private static IEnumerable<DateTime> Fechas(DateTime primera, int dia, Frecuencia frecuencia, Intervalo rango)
    {
        if (rango.Incluye(primera)) yield return primera;
        if (frecuencia is not (Frecuencia.Mensual or Frecuencia.Quincenal)) yield break;
        var local = Intervalo.Local(primera);
        var inicio = Intervalo.Local(rango.Inicio);
        var fin = Intervalo.Local(rango.Fin);
        for (var mes = new DateTime(inicio.Year, inicio.Month, 1); mes < fin; mes = mes.AddMonths(1))
        {
            foreach (var fecha in AgendaPersonal.FechasDelMes(mes, dia, frecuencia, local.TimeOfDay))
            {
                var utc = Intervalo.Utc(fecha);
                if (utc > primera && rango.Incluye(utc)) yield return utc;
            }
        }
    }

    internal static async Task<List<EventoPersonalDto>> Eventos(IDatos db, Intervalo rango, bool proximos, CancellationToken ct)
    {
        var eventos = new List<EventoPersonalDto>();
        if (!proximos)
        {
            eventos.AddRange(await db.Listar(db.Asientos(rango).Select(x => new EventoPersonalDto(
                x.IngresoPersonalId ?? x.GastoPersonalId!.Value, x.Tipo == TipoMovimiento.Ingreso ?
                    TipoEventoPersonal.Ingreso : TipoEventoPersonal.Gasto,
                x.Descripcion, x.Fecha, x.Monto, x.CuentaId, EstadoEventoPersonal.Registrado)), ct));
            var ingresos = await db.Listar(db.Leer<IngresoPersonal>().Where(i => i.Estado == EstadoRegistro.Activo &&
                i.ProximaEjecucion != null && i.ProximaEjecucion < rango.Fin), ct);
            foreach (var i in ingresos)
                foreach (var fecha in Fechas(i.ProximaEjecucion!.Value, i.DiaCobro ?? Intervalo.Local(i.Fecha).Day, i.Frecuencia, rango))
                    eventos.Add(new(i.Id, TipoEventoPersonal.Ingreso, i.Nombre, fecha, i.Monto, i.CuentaId, EstadoEventoPersonal.Previsto));
        }
        var gastos = await db.Listar(db.Leer<GastoPersonal>().Where(g => g.Estado == EstadoRegistro.Activo &&
            g.ProximaEjecucion != null && g.ProximaEjecucion < rango.Fin), ct);
        foreach (var g in gastos)
            foreach (var fecha in Fechas(g.ProximaEjecucion!.Value, g.DiaPago ?? Intervalo.Local(g.Fecha).Day, g.Frecuencia, rango))
                eventos.Add(new(g.Id, TipoEventoPersonal.Gasto, g.Descripcion, fecha, g.Monto, g.CuentaId, EstadoEventoPersonal.Previsto));
        var avisos = await db.Listar(db.Leer<Recordatorio>().Where(x => x.Estado == EstadoRegistro.Activo && x.Fecha < rango.Fin &&
            (x.Fecha >= rango.Inicio || x.Frecuencia == Frecuencia.Mensual || x.Frecuencia == Frecuencia.Quincenal)), ct);
        foreach (var aviso in avisos)
        {
            if (proximos && aviso.Completado) continue;
            foreach (var fecha in Fechas(aviso.Fecha, Intervalo.Local(aviso.Fecha).Day,
                aviso.Completado ? Frecuencia.Unica : aviso.Frecuencia, rango))
                eventos.Add(new(aviso.Id, TipoEventoPersonal.Recordatorio, aviso.Titulo, fecha, aviso.Monto, null,
                    aviso.Completado ? EstadoEventoPersonal.Completado : EstadoEventoPersonal.Previsto));
        }
        return eventos.OrderBy(e => e.Fecha).ThenBy(e => e.Id).ToList();
    }

    public async Task<CalendarioPersonalDto> Handle(CalendarioPersonal r, CancellationToken ct)
    {
        var mes = MesPersonal.Obtener(r.Anio, r.Mes, reloj.GetUtcNow().UtcDateTime);
        var eventos = await Eventos(db, mes.Rango, false, ct);
        static decimal Sumar(IEnumerable<EventoPersonalDto> grupo, TipoEventoPersonal tipo) =>
            grupo.Where(e => e.Tipo == tipo).Sum(e => e.Monto ?? 0);
        var dias = eventos.GroupBy(e => DateOnly.FromDateTime(Intervalo.Local(e.Fecha))).Select(g =>
            new DiaPersonalDto(g.Key, g.ToList(), Sumar(g, TipoEventoPersonal.Ingreso), Sumar(g, TipoEventoPersonal.Gasto))).ToList();
        var ingresos = dias.Sum(d => d.Ingresos);
        var gastos = dias.Sum(d => d.Gastos);
        var previstos = eventos.Where(e => e.Estado == EstadoEventoPersonal.Previsto);
        return new(mes.Anio, mes.Mes, dias, ingresos, gastos, ingresos - gastos, Sumar(previstos, TipoEventoPersonal.Ingreso),
            Sumar(previstos, TipoEventoPersonal.Gasto));
    }
}
