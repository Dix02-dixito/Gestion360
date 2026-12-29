using Gestion360.Application.Finanzas;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Domain.CalculoVenta;

namespace Gestion360.Application.Comercio;

public sealed record DashboardNegocio : IRequest<DashboardDto>
{
    public DateOnly? Desde { get; init; }
    public DateOnly? Hasta { get; init; }
    public string? Periodo { get; init; }
}

public sealed record Indicador(decimal Valor, decimal Anterior, decimal? VariacionPorcentaje);
public sealed record IndicadoresDto(Indicador VentasTotales, Indicador DineroCobrado, Indicador Gastos, Indicador Ganancias,
    Indicador MargenRentabilidad, Indicador InversionInventario, Indicador PedidosPendientes, Indicador ProductosStockBajo);
public sealed record SerieDto(string Periodo, decimal Monto);
public sealed record FlujoDto(string Mes, decimal Ingresos, decimal Egresos);
public sealed record GrupoMontoDto(string Nombre, decimal Monto);
public sealed record RendimientoDto(Guid ProductoId, string Nombre, int Unidades, decimal Ventas, decimal Ganancia,
    decimal? DiasParaAgotar);
public sealed record InmovilizadoDto(Guid ProductoId, string Nombre, int Ventas30Dias, int Stock, decimal MontoInmovilizado);
public sealed record FrecuenteDto(Guid ProductoId, string Nombre, int Pedidos, int Unidades);
public sealed record DashboardDto(DateTime Desde, DateTime HastaExclusivo, IndicadoresDto Kpis,
    List<SerieDto> VentasMensuales, List<SerieDto> VentasSemanales, List<FlujoDto> IngresosVsEgresos,
    List<SerieDto> GananciasMensuales, List<RendimientoDto> MasVendidos, List<RendimientoDto> MasRentables,
    List<RendimientoDto> MayorRotacion, List<GrupoMontoDto> CategoriasConMasIngresos, List<GrupoMontoDto> GastosPorCategoria,
    List<InmovilizadoDto> SinMovimiento, List<FrecuenteDto> PedidosMasFrecuentes);

public sealed class Dashboard(IDatos db, TimeProvider reloj) : IRequestHandler<DashboardNegocio, DashboardDto>
{
    private sealed record Totales(decimal Ventas, decimal Cobrado, decimal Gastos, decimal Ganancias, decimal Margen,
        decimal Inversion, int Pedidos, int Pocos);

    private static Indicador Kpi(decimal actual, decimal anterior) => new(actual, anterior,
        anterior == 0 ? (actual == 0 ? 0 : null) : Redondear((actual - anterior) * 100 / Math.Abs(anterior)));

    private static (Intervalo Actual, Intervalo Previo) Periodos(DashboardNegocio r, DateTime ahora)
    {
        if (r.Desde == null && r.Hasta == null)
        {
            var rango = Intervalo.Crear(ahora, r.Periodo ?? "mes-actual", null, null);
            var meses = r.Periodo switch { "ultimos-3-meses" => 3, "ultimos-6-meses" => 6, "anio" => 12, _ => 1 };
            return (rango, new(rango.Inicio.AddMonths(-meses), rango.Inicio));
        }
        var hasta = r.Hasta ?? DateOnly.FromDateTime(Intervalo.Local(ahora));
        var desde = r.Desde ?? new DateOnly(hasta.Year, hasta.Month, 1);
        var actual = Intervalo.Crear(ahora, r.Periodo, desde, hasta);
        var duracion = actual.Fin - actual.Inicio;
        Reglas.Exigir(duracion.TotalDays <= 3660 && actual.Inicio.Ticks >= duracion.Ticks, "desde", "Usa un intervalo de hasta diez años.");
        return (actual, new(actual.Inicio - duracion, actual.Inicio));
    }

    public async Task<DashboardDto> Handle(DashboardNegocio r, CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var (actual, previo) = Periodos(r, ahora);
        var corte = actual.Fin < ahora ? actual.Fin : ahora.AddTicks(1);
        var ultimos = corte.AddDays(-30);
        var inicio = previo.Inicio < ultimos ? previo.Inicio : ultimos;
        var productos = (await db.Listar(db.Leer<Producto>(true), ct)).ToDictionary(p => p.Id);
        var categorias = (await db.Listar(db.Leer<Categoria>(true), ct)).ToDictionary(c => c.Id, c => c.Nombre);
        var rubros = (await db.Listar(db.Leer<CategoriaFinanciera>(true), ct)).ToDictionary(c => c.Id, c => c.Nombre);
        var ventas = db.Leer<Venta>().Where(v => v.Fecha >= inicio && v.Fecha < actual.Fin && v.Situacion != EstadoVenta.Anulada);
        var lineas = await db.Listar(from v in ventas
                                     join d in db.Leer<VentaDetalle>() on v.Id equals d.VentaId
                                     select new { v.Fecha, d.ProductoId, d.Cantidad, d.Total, Costo = d.CostoUnitario * d.Cantidad, d.VentaId }, ct);
        var rangoResultados = new Intervalo(previo.Inicio, actual.Fin);
        var caja = await MovimientoOperacion.Cargar(db, rangoResultados, ct);
        var ajustes = await AjusteVenta.Cargar(db, rangoResultados, ct);
        var cambios = await db.Listar(db.Leer<MovimientoInventario>().Where(m => m.ProductoId != null && m.Fecha >= previo.Inicio)
            .Select(m => new { Id = m.ProductoId!.Value, m.Fecha, m.Cantidad }), ct);
        var historia = await db.Listar(db.Leer<PedidoHistorialEstado>().Where(h => h.Fecha < actual.Fin)
            .Select(h => new { h.PedidoId, h.Fecha, h.Situacion }), ct);
        var pedidos = await db.Listar(from p in db.Leer<Pedido>(true)
                                      join d in db.Leer<PedidoDetalle>() on p.Id equals d.PedidoId
                                      where p.Fecha >= actual.Inicio && p.Fecha < actual.Fin && p.Situacion != EstadoPedido.Cancelado
                                      select new { d.PedidoId, d.ProductoId, d.Cantidad }, ct);

        Dictionary<Guid, int> Existencias(DateTime fin)
        {
            var variacion = cambios.Where(m => m.Fecha >= fin).GroupBy(m => m.Id)
                .ToDictionary(g => g.Key, g => (int)g.Sum(m => m.Cantidad));
            return productos.Values.Where(p => p.Estado == EstadoRegistro.Activo &&
                (p.CreatedAt < fin || lineas.Any(d => d.ProductoId == p.Id && d.Fecha < fin)))
                .ToDictionary(p => p.Id, p => p.Stock - variacion.GetValueOrDefault(p.Id));
        }

        Totales Medir(Intervalo intervalo, Dictionary<Guid, int> stock)
        {
            var detalle = lineas.Where(l => intervalo.Incluye(l.Fecha)).ToList();
            var movimientos = caja.Where(m => intervalo.Incluye(m.Fecha)).ToList();
            var monto = detalle.Sum(l => l.Total);
            var cobros = movimientos.Where(m => m.Origen == OrigenMovimiento.Cobro).Sum(m => m.Monto);
            var resultado = Resultado.Calcular(monto, detalle.Sum(l => l.Costo),
                ajustes.Where(d => intervalo.Incluye(d.Fecha)), movimientos);
            var pendientes = historia.Where(h => h.Fecha < intervalo.Fin).GroupBy(h => h.PedidoId)
                .Count(g => g.OrderByDescending(h => h.Fecha).First().Situacion is not (EstadoPedido.Entregado or EstadoPedido.Cancelado));
            return new(monto, cobros, resultado.Gastos, resultado.Neta, resultado.Margen(resultado.Neta),
                stock.Sum(x => x.Value * productos[x.Key].Costo), pendientes, stock.Count(x => x.Value <= productos[x.Key].StockMinimo));
        }

        var stock = Existencias(actual.Fin);
        var a = Medir(actual, stock);
        var b = Medir(previo, Existencias(previo.Fin));
        var kpis = new IndicadoresDto(Kpi(a.Ventas, b.Ventas), Kpi(a.Cobrado, b.Cobrado), Kpi(a.Gastos, b.Gastos),
            Kpi(a.Ganancias, b.Ganancias), Kpi(a.Margen, b.Margen), Kpi(a.Inversion, b.Inversion),
            Kpi(a.Pedidos, b.Pedidos), Kpi(a.Pocos, b.Pocos));
        var actuales = lineas.Where(l => actual.Incluye(l.Fecha)).ToList();
        var movimientos = caja.Where(m => actual.Incluye(m.Fecha)).ToList();
        var mensuales = new List<SerieDto>();
        var ganancias = new List<SerieDto>();
        var flujos = new List<FlujoDto>();
        var primerMes = actual.Inicio.AddDays(1 - actual.Inicio.Day);
        for (var mes = primerMes; mes < actual.Fin; mes = mes.AddMonths(1))
        {
            var etiqueta = mes.ToString("yyyy-MM");
            var detalle = actuales.Where(d => d.Fecha >= mes && d.Fecha < mes.AddMonths(1)).ToList();
            var flujo = movimientos.Where(m => m.Fecha >= mes && m.Fecha < mes.AddMonths(1)).ToList();
            mensuales.Add(new(etiqueta, detalle.Sum(d => d.Total)));
            flujos.Add(new(etiqueta, flujo.Where(m => m.Tipo == TipoMovimiento.Ingreso).Sum(m => m.Monto),
                flujo.Where(m => m.Tipo == TipoMovimiento.Egreso).Sum(m => m.Monto)));
            ganancias.Add(new(etiqueta, Resultado.Calcular(detalle.Sum(d => d.Total), detalle.Sum(d => d.Costo),
                ajustes.Where(d => actual.Incluye(d.Fecha) && d.Fecha >= mes && d.Fecha < mes.AddMonths(1)), flujo).Neta));
        }
        var semanales = new List<SerieDto>();
        for (var lunes = actual.Inicio.AddDays(-((int)actual.Inicio.DayOfWeek + 6) % 7); lunes < actual.Fin; lunes = lunes.AddDays(7))
            semanales.Add(new(lunes.ToString("yyyy-MM-dd"), actuales.Where(d => d.Fecha >= lunes && d.Fecha < lunes.AddDays(7)).Sum(d => d.Total)));

        var treinta = lineas.Where(d => d.Fecha >= ultimos && d.Fecha < corte).ToLookup(d => d.ProductoId);
        var ranking = actuales.GroupBy(l => l.ProductoId).Select(g =>
        {
            var ritmo = treinta[g.Key].Sum(l => l.Cantidad);
            return new RendimientoDto(g.Key, productos[g.Key].Nombre, g.Sum(l => l.Cantidad), g.Sum(l => l.Total),
                g.Sum(l => l.Total - l.Costo), ritmo == 0 ? null : Redondear(stock.GetValueOrDefault(g.Key) * 30m / ritmo));
        }).ToList();
        var ingresos = actuales.GroupBy(l => productos[l.ProductoId].CategoriaId)
            .Select(g => new GrupoMontoDto(categorias[g.Key], g.Sum(l => l.Total))).OrderByDescending(g => g.Monto).ToList();
        var gastos = movimientos.Where(m => m.Tipo == TipoMovimiento.Egreso && m.Operativo)
            .GroupBy(m => m.CategoriaFinancieraId.HasValue ? rubros[m.CategoriaFinancieraId.Value] :
                m.Origen == OrigenMovimiento.Devolucion ? "Devoluciones" : "Sin categoría")
            .Select(g => new GrupoMontoDto(g.Key, g.Sum(m => m.Monto))).OrderByDescending(g => g.Monto).ToList();
        var lentos = stock.Where(x => x.Value > 0).Select(x => new InmovilizadoDto(x.Key, productos[x.Key].Nombre,
            treinta[x.Key].Select(l => l.VentaId).Distinct().Count(), x.Value, x.Value * productos[x.Key].Costo))
            .Where(x => x.Ventas30Dias < 10).OrderByDescending(x => x.MontoInmovilizado).ToList();
        var frecuentes = pedidos.GroupBy(d => d.ProductoId).Select(g => new FrecuenteDto(g.Key, productos[g.Key].Nombre,
            g.Select(d => d.PedidoId).Distinct().Count(), g.Sum(d => d.Cantidad))).OrderByDescending(g => g.Pedidos).Take(10).ToList();
        return new(actual.Inicio, actual.Fin, kpis, mensuales, semanales, flujos, ganancias,
            ranking.OrderByDescending(x => x.Unidades).Take(10).ToList(), ranking.OrderByDescending(x => x.Ganancia).Take(10).ToList(),
            ranking.Where(x => x.DiasParaAgotar.HasValue && stock.GetValueOrDefault(x.ProductoId) > 0)
                .OrderBy(x => x.DiasParaAgotar).Take(10).ToList(), ingresos, gastos, lentos, frecuentes);
    }
}
