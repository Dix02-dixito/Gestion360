using Gestion360.Application.Comercio;
using Gestion360.Application.Finanzas;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Domain.CalculoVenta;

namespace Gestion360.Application.Personal;

public sealed record DashboardPersonal(string? Periodo, DateOnly? Desde, DateOnly? Hasta) : IRequest<DashboardPersonalDto>;
public sealed record ReportesPersonales(string? Periodo, DateOnly? Desde, DateOnly? Hasta) : IRequest<ReportesPersonalesDto>;
public sealed record MesFinanzasDto(string Mes, decimal Ingresos, decimal Gastos, decimal Ahorro, decimal AhorroAcumulado,
    decimal? TasaAhorro);
public sealed record TotalCategoriaDto(Guid? CategoriaId, string Nombre, decimal Monto, decimal Porcentaje);
public sealed record ComparacionPersonalDto(Guid CategoriaId, string Categoria, List<SerieDto> Meses);
public sealed record ReportesPersonalesDto(DateTime Desde, DateTime HastaExclusivo, decimal AhorroAcumulado,
    MesFinanzasDto? MejorMes, decimal GastoPromedio, List<MesFinanzasDto> Mensual, List<ComparacionPersonalDto> ComparativoPorCategoria);
public sealed record SugerenciaPersonalDto(string Detalle, decimal AhorroPotencial);
public sealed record DashboardPersonalDto(DateTime Desde, DateTime HastaExclusivo, decimal Ingresos, decimal Gastos,
    decimal Balance, decimal? TasaAhorro, MetaAhorroDto? Meta, decimal? PorcentajeAhorroMeta, decimal GastosFijos,
    decimal GastosVariables, decimal GastosHormiga, decimal SaldoCuentasPersonales, decimal Presupuesto, decimal PresupuestoDisponible,
    List<EventoPersonalDto> ProximosPagos, List<TotalCategoriaDto> DistribucionPorCategoria, List<TotalCategoriaDto> FuentesIngreso,
    List<MesFinanzasDto> ComparativoSeisMeses, List<SugerenciaPersonalDto> Recomendaciones);

public sealed class Indicadores(IDatos db, TimeProvider reloj) : IRequestHandler<DashboardPersonal, DashboardPersonalDto>,
    IRequestHandler<ReportesPersonales, ReportesPersonalesDto>
{
    private sealed record Apunte(DateTime Fecha, decimal Monto, TipoMovimiento Tipo, Guid? CategoriaId, string Descripcion, TipoPersonal? Clase)
    {
        public MesPersonal Mes => MesPersonal.De(Intervalo.Local(Fecha));
    }

    private Task<List<Apunte>> Cargar(Intervalo rango, CancellationToken ct)
    {
        var gastos = db.Leer<GastoPersonal>(true);
        return db.Listar(db.Asientos(rango).Select(m => new Apunte(m.Fecha, m.Monto, m.Tipo,
            m.CategoriaPersonalId, m.Descripcion, gastos.Where(g => g.Id == m.GastoPersonalId)
                .Select(g => (TipoPersonal?)g.Tipo).FirstOrDefault())), ct);
    }

    private async Task<Dictionary<Guid, string>> Categorias(CancellationToken ct) =>
        (await db.Listar(db.Leer<CategoriaPersonal>(true).Select(c => new { c.Id, c.Nombre }), ct)).ToDictionary(c => c.Id, c => c.Nombre);

    private static decimal? Tasa(decimal ahorro, decimal ingreso) => ingreso > 0 ? Redondear(ahorro * 100 / ingreso) : null;

    private static List<MesFinanzasDto> Serie(IEnumerable<Apunte> apuntes, MesPersonal inicio, MesPersonal fin)
    {
        var porMes = apuntes.ToLookup(a => a.Mes);
        var serie = new List<MesFinanzasDto>();
        decimal acumulado = 0;
        for (var mes = inicio; mes.Clave <= fin.Clave; mes = mes.Mover(1))
        {
            var ingresos = porMes[mes].Where(x => x.Tipo == TipoMovimiento.Ingreso).Sum(x => x.Monto);
            var gastos = porMes[mes].Where(x => x.Tipo == TipoMovimiento.Egreso).Sum(x => x.Monto);
            var balance = ingresos - gastos;
            acumulado += balance;
            serie.Add(new(mes.Inicio.ToString("yyyy-MM"), ingresos, gastos, balance, acumulado, Tasa(balance, ingresos)));
        }
        return serie;
    }

    private static (MesPersonal Inicio, MesPersonal Fin) Meses(Intervalo rango)
    {
        Reglas.Exigir((rango.Fin - rango.Inicio).TotalDays <= 3660, "desde", "Usa un intervalo de hasta diez años.");
        return (MesPersonal.De(Intervalo.Local(rango.Inicio)), MesPersonal.De(Intervalo.Local(rango.Fin.AddTicks(-1))));
    }

    public async Task<ReportesPersonalesDto> Handle(ReportesPersonales r, CancellationToken ct)
    {
        var rango = Periodos.Informe(reloj.GetUtcNow().UtcDateTime, r.Periodo, r.Desde, r.Hasta, "ultimos-6-meses");
        var (primero, ultimo) = Meses(rango);
        var apuntes = await Cargar(rango, ct);
        var serie = Serie(apuntes, primero, ultimo);
        var categorias = await Categorias(ct);
        var comparativo = apuntes.Where(a => a.Tipo == TipoMovimiento.Egreso && a.CategoriaId.HasValue)
            .GroupBy(a => a.CategoriaId!.Value).Select(g =>
            {
                var totales = g.GroupBy(a => a.Mes.Inicio.ToString("yyyy-MM")).ToDictionary(x => x.Key, x => x.Sum(a => a.Monto));
                return new ComparacionPersonalDto(g.Key, categorias[g.Key],
                    serie.Select(m => new SerieDto(m.Mes, totales.GetValueOrDefault(m.Mes))).ToList());
            }).OrderBy(x => x.Categoria).ToList();
        var mejor = serie.Where(x => x.Ingresos > 0 || x.Gastos > 0).MaxBy(x => x.Ahorro);
        return new(rango.Inicio, rango.Fin, serie.Sum(m => m.Ahorro), mejor, Redondear(serie.Average(x => x.Gastos)), serie, comparativo);
    }

    public async Task<DashboardPersonalDto> Handle(DashboardPersonal r, CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var rango = Periodos.Informe(ahora, r.Periodo, r.Desde, r.Hasta, "mes-actual");
        var (primero, ultimo) = Meses(rango);
        var hasta = rango.Incluye(ahora) ? MesPersonal.De(Intervalo.Local(ahora)) : ultimo;
        var desde = hasta.Mover(-5);
        var inicio = desde.Rango.Inicio < rango.Inicio ? desde.Rango.Inicio : rango.Inicio;
        var todos = await Cargar(new(inicio, rango.Fin), ct);
        var serie = Serie(todos, desde, hasta);
        var actuales = todos.Where(x => rango.Incluye(x.Fecha)).ToList();
        var cobros = actuales.Where(x => x.Tipo == TipoMovimiento.Ingreso).ToList();
        var pagos = actuales.Where(x => x.Tipo == TipoMovimiento.Egreso).ToList();
        var ingresos = cobros.Sum(x => x.Monto);
        var gastos = pagos.Sum(x => x.Monto);
        var balance = ingresos - gastos;
        var fijos = pagos.Where(x => x.Clase == TipoPersonal.Fijo).Sum(x => x.Monto);
        var nombres = await Categorias(ct);
        var distribucion = pagos.GroupBy(x => x.CategoriaId).Select(g =>
            new TotalCategoriaDto(g.Key, nombres.GetValueOrDefault(g.Key ?? Guid.Empty, "Sin categoría"),
                g.Sum(a => a.Monto), Tasa(g.Sum(a => a.Monto), gastos) ?? 0)).OrderByDescending(x => x.Monto).ToList();
        var fuentes = cobros.GroupBy(x => new { x.CategoriaId, Nombre = nombres.GetValueOrDefault(x.CategoriaId ?? Guid.Empty, x.Descripcion) })
            .Select(g => new TotalCategoriaDto(g.Key.CategoriaId, g.Key.Nombre, g.Sum(x => x.Monto),
                Tasa(g.Sum(x => x.Monto), ingresos) ?? 0)).OrderByDescending(x => x.Monto).ToList();
        var saldo = await db.Sumar(db.Leer<Cuenta>().Where(c => c.Espacio == Espacio.Personal).Select(x => x.Saldo), ct);
        var presupuesto = await db.Sumar(db.Leer<Presupuesto>().Where(p => p.Anio * 100 + p.Mes >= primero.Clave &&
            p.Anio * 100 + p.Mes <= ultimo.Clave).Select(p => p.Monto), ct);
        var hormigas = await db.Listar(db.Leer<GastoHormiga>().Where(h => h.Estado == EstadoRegistro.Activo &&
            h.Anio * 100 + h.Mes >= primero.Clave && h.Anio * 100 + h.Mes <= ultimo.Clave), ct);
        var hormiga = hormigas.Sum(h => h.CostoUnitario * h.VecesAlMes);
        var meta = await db.Primero(db.Leer<MetaAhorro>().Where(m => m.Estado == EstadoRegistro.Activo && m.Fecha < rango.Fin)
            .OrderByDescending(m => m.Fecha).ThenBy(m => m.Id), ct);
        var numMeses = (ultimo.Anio - primero.Anio) * 12 + ultimo.Mes - primero.Mes + 1;
        var objetivo = meta?.AhorroMensualObjetivo * numMeses;
        var proximos = await Calendario.Eventos(db, new(ahora, ahora.AddDays(30)), true, ct);
        var sugerencias = new List<SugerenciaPersonalDto>();
        var mayor = hormigas.GroupBy(x => x.Descripcion).Select(g => new { Nombre = g.Key, Monto = g.Sum(x => x.CostoUnitario * x.VecesAlMes) })
            .MaxBy(x => x.Monto);
        if (mayor != null) sugerencias.Add(new($"Reduce un 25 % el gasto en {mayor.Nombre}.", Redondear(mayor.Monto * 0.25m)));
        foreach (var grupo in distribucion.Where(x => x.Nombre is "Entretenimiento" or "Compras personales" or "Suscripciones"))
            sugerencias.Add(new($"Revisa {grupo.Nombre} y prueba reducir un 10 % su importe.", Redondear(grupo.Monto * 0.1m)));
        return new(rango.Inicio, rango.Fin, ingresos, gastos, balance, Tasa(balance, ingresos), meta == null ? null : Ahorro.Ver(meta),
            objetivo is > 0 ? Tasa(Math.Max(0, balance), objetivo.Value) : null, fijos, gastos - fijos, hormiga,
            saldo, presupuesto, presupuesto - gastos, proximos, distribucion, fuentes, serie, sugerencias);
    }
}
