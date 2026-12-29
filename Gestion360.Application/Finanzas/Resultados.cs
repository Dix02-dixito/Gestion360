using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Domain.CalculoVenta;

namespace Gestion360.Application.Finanzas;

public record FiltrosReporte : FiltrosFecha
{
    internal Intervalo Rango(DateTime ahora, string predeterminado = "ultimos-6-meses") =>
        Periodos.Informe(ahora, Periodo, Desde, Hasta, predeterminado);
}

public sealed record EstadoResultados(DateOnly? Desde, DateOnly? Hasta, string? Periodo) : IRequest<EstadoResultadosDto>;
public sealed record ComparativoMensual : FiltrosReporte, IRequest<Pagina<MesComparativoDto>>;
public sealed record MargenMensual : FiltrosReporte, IRequest<Pagina<MesMargenDto>>;
public sealed record VentasPorMetodo : FiltrosReporte, IRequest<Pagina<VentasMetodoDto>>;
public sealed record VentasMetodoDto(MetodoPago Metodo, int Cantidad, decimal Ventas, decimal ParticipacionPorcentaje, decimal Cobros);
public sealed record EstadoResultadosDto(DateTime Desde, DateTime HastaExclusivo, decimal Ventas, decimal IgvFacturado,
    decimal Devoluciones, decimal VentasNetas, decimal CostoVentas, decimal GananciaBruta, decimal OtrosIngresos,
    decimal Gastos, decimal GananciaNeta, decimal MargenPorcentaje, List<GrupoMontoDto> GastosPorCategoria);
public sealed record MesComparativoDto(string Mes, decimal VentasNetas, decimal OtrosIngresos, decimal Ingresos,
    decimal CostoVentas, decimal Gastos, decimal Egresos, decimal GananciaNeta);
public sealed record MesMargenDto(string Mes, decimal VentasNetas, decimal GananciaBruta, decimal GananciaNeta,
    decimal MargenBrutoPorcentaje, decimal MargenNetoPorcentaje);

internal sealed record MovimientoOperacion(DateTime Fecha, OrigenMovimiento Origen, TipoMovimiento Tipo, decimal Monto,
    Guid? CategoriaFinancieraId)
{
    public bool Operativo => Origen is OrigenMovimiento.Manual or OrigenMovimiento.Recurrente;
    public static Task<List<MovimientoOperacion>> Cargar(IDatos db, Intervalo rango, CancellationToken ct) =>
        db.Listar(db.Leer<MovimientoFinanciero>().Where(m => m.Fecha >= rango.Inicio && m.Fecha < rango.Fin &&
            m.Espacio == Espacio.Negocio && m.AnuladoEn == null && m.Origen != OrigenMovimiento.Anulacion &&
            m.Origen != OrigenMovimiento.Transferencia)
            .Select(m => new MovimientoOperacion(m.Fecha, m.Origen, m.Tipo, m.Monto, m.CategoriaFinancieraId)), ct);
}

internal sealed record AjusteVenta(DateTime Fecha, Guid ProductoId, int UnidadesDevueltas, decimal Monto, decimal AjusteCosto)
{
    // Una devolución se reconoce al resolverla, incluso si la venta se originó en otro mes.
    public static Task<List<AjusteVenta>> Cargar(IDatos db, Intervalo rango, CancellationToken ct) =>
        db.Listar(from d in db.Leer<Devolucion>(true)
                  join l in db.Leer<VentaDetalle>() on new { d.VentaId, d.ProductoId }
                      equals new { VentaId = (Guid?)l.VentaId, ProductoId = (Guid?)l.ProductoId }
                  join v in db.Leer<Venta>() on l.VentaId equals v.Id
                  where d.Situacion == EstadoDevolucion.Aprobada && v.Situacion != EstadoVenta.Anulada &&
                    d.ResueltaEn >= rango.Inicio && d.ResueltaEn < rango.Fin
                  select new AjusteVenta(d.ResueltaEn!.Value, l.ProductoId,
                      d.Solucion == SolucionDevolucion.Cambio ? 0 : d.Cantidad,
                      d.Solucion == SolucionDevolucion.Cambio ? 0m : d.Monto,
                      ((d.Solucion == SolucionDevolucion.Cambio ? d.Cantidad : 0) -
                          (d.ReingresarStock ? d.Cantidad : 0)) * l.CostoUnitario), ct);
}

internal sealed record Resultado(decimal Ventas, decimal Devoluciones, decimal CostoVentas, decimal OtrosIngresos, decimal Gastos)
{
    public decimal VentasNetas => Ventas - Devoluciones;
    public decimal Bruta => VentasNetas - CostoVentas;
    public decimal Neta => Bruta + OtrosIngresos - Gastos;
    public decimal Margen(decimal utilidad) => VentasNetas <= 0 ? 0 : Redondear(utilidad / VentasNetas * 100);

    public static Resultado Calcular(decimal ventas, decimal costo, IEnumerable<AjusteVenta> ajustes,
        IEnumerable<MovimientoOperacion> movimientos)
    {
        decimal devuelto = 0, ingresos = 0, gastos = 0;
        foreach (var ajuste in ajustes)
        {
            devuelto += ajuste.Monto;
            costo += ajuste.AjusteCosto;
        }
        foreach (var m in movimientos.Where(m => m.Operativo))
        {
            if (m.Tipo == TipoMovimiento.Ingreso) ingresos += m.Monto;
            else gastos += m.Monto;
        }
        return new(ventas, devuelto, costo, ingresos, gastos);
    }
}

public sealed class Resultados(IDatos db, TimeProvider reloj) : IRequestHandler<EstadoResultados, EstadoResultadosDto>,
    IRequestHandler<ComparativoMensual, Pagina<MesComparativoDto>>, IRequestHandler<MargenMensual, Pagina<MesMargenDto>>,
    IRequestHandler<VentasPorMetodo, Pagina<VentasMetodoDto>>
{
    private sealed record VentaPeriodo(DateTime Fecha, decimal Total, decimal Igv, decimal Costo);
    private sealed record Datos(List<VentaPeriodo> Ventas, List<MovimientoOperacion> Movimientos, List<AjusteVenta> Ajustes)
    {
        public Resultado Total() => Resultado.Calcular(Ventas.Sum(x => x.Total), Ventas.Sum(x => x.Costo), Ajustes, Movimientos);
    }

    private IQueryable<Venta> Ventas(Intervalo rango) => db.Leer<Venta>().Where(v =>
        v.Situacion != EstadoVenta.Anulada && v.Fecha >= rango.Inicio && v.Fecha < rango.Fin);

    private async Task<Datos> Cargar(Intervalo rango, CancellationToken ct)
    {
        var detalles = db.Leer<VentaDetalle>();
        var ventas = await db.Listar(Ventas(rango).Select(v => new VentaPeriodo(v.Fecha, v.Total, v.Igv,
            detalles.Where(l => l.VentaId == v.Id).Sum(l => l.Cantidad * l.CostoUnitario))), ct);
        return new(ventas, await MovimientoOperacion.Cargar(db, rango, ct), await AjusteVenta.Cargar(db, rango, ct));
    }

    public async Task<EstadoResultadosDto> Handle(EstadoResultados f, CancellationToken ct)
    {
        var rango = Periodos.Informe(reloj.GetUtcNow().UtcDateTime, f.Periodo, f.Desde, f.Hasta, "mes-actual");
        var datos = await Cargar(rango, ct);
        var r = datos.Total();
        var rubros = (await db.Listar(db.Leer<CategoriaFinanciera>(true), ct)).ToDictionary(c => c.Id, c => c.Nombre);
        var gastos = datos.Movimientos.Where(m => m.Operativo && m.Tipo == TipoMovimiento.Egreso)
            .GroupBy(m => m.CategoriaFinancieraId).Select(g => new GrupoMontoDto(
                rubros.GetValueOrDefault(g.Key ?? Guid.Empty, "Sin categoría"), g.Sum(x => x.Monto)))
            .OrderByDescending(x => x.Monto).ToList();
        return new(rango.Inicio, rango.Fin, r.Ventas, datos.Ventas.Sum(x => x.Igv), r.Devoluciones, r.VentasNetas,
            r.CostoVentas, r.Bruta, r.OtrosIngresos, r.Gastos, r.Neta, r.Margen(r.Neta), gastos);
    }

    private async Task<List<(string Mes, Resultado Datos)>> Meses(FiltrosReporte f, CancellationToken ct)
    {
        var rango = f.Rango(reloj.GetUtcNow().UtcDateTime);
        var d = await Cargar(rango, ct);
        static string Mes(DateTime fecha) => Intervalo.Local(fecha).ToString("yyyy-MM");
        var ventas = d.Ventas.ToLookup(v => Mes(v.Fecha));
        var ajustes = d.Ajustes.ToLookup(a => Mes(a.Fecha));
        var movimientos = d.Movimientos.ToLookup(m => Mes(m.Fecha));
        var primerDia = Intervalo.Local(rango.Inicio).Date;
        var fin = Intervalo.Local(rango.Fin);
        var filas = new List<(string, Resultado)>();
        for (var mes = primerDia.AddDays(1 - primerDia.Day); mes < fin; mes = mes.AddMonths(1))
        {
            var clave = mes.ToString("yyyy-MM");
            if (f.Texto.Length > 0 && !clave.Contains(f.Texto)) continue;
            filas.Add((clave, Resultado.Calcular(ventas[clave].Sum(v => v.Total), ventas[clave].Sum(v => v.Costo),
                ajustes[clave], movimientos[clave])));
        }
        return filas;
    }

    public async Task<Pagina<MesComparativoDto>> Handle(ComparativoMensual f, CancellationToken ct)
    {
        f.Validar("mes", "ventasNetas", "ingresos", "egresos", "gananciaNeta");
        var q = (await Meses(f, ct)).Select(x => new MesComparativoDto(x.Mes, x.Datos.VentasNetas,
            x.Datos.OtrosIngresos, x.Datos.VentasNetas + x.Datos.OtrosIngresos, x.Datos.CostoVentas, x.Datos.Gastos,
            x.Datos.CostoVentas + x.Datos.Gastos, x.Datos.Neta)).AsQueryable();
        var orden = f.SortBy switch
        {
            "ventasNetas" => f.Orden(q, x => x.VentasNetas),
            "ingresos" => f.Orden(q, x => x.Ingresos),
            "egresos" => f.Orden(q, x => x.Egresos),
            "gananciaNeta" => f.Orden(q, x => x.GananciaNeta),
            _ => f.Orden(q, x => x.Mes)
        };
        return f.Paginar(orden.ThenBy(x => x.Mes), q.Count());
    }

    public async Task<Pagina<MesMargenDto>> Handle(MargenMensual f, CancellationToken ct)
    {
        f.Validar("mes", "margenBrutoPorcentaje", "margenNetoPorcentaje");
        var q = (await Meses(f, ct)).Select(x => new MesMargenDto(x.Mes, x.Datos.VentasNetas, x.Datos.Bruta,
            x.Datos.Neta, x.Datos.Margen(x.Datos.Bruta), x.Datos.Margen(x.Datos.Neta))).AsQueryable();
        var orden = f.SortBy switch
        {
            "margenBrutoPorcentaje" => f.Orden(q, x => x.MargenBrutoPorcentaje),
            "margenNetoPorcentaje" => f.Orden(q, x => x.MargenNetoPorcentaje),
            _ => f.Orden(q, x => x.Mes)
        };
        return f.Paginar(orden.ThenBy(x => x.Mes), q.Count());
    }

    public async Task<Pagina<VentasMetodoDto>> Handle(VentasPorMetodo f, CancellationToken ct)
    {
        f.Validar("metodo", "cantidad", "ventas", "cobros");
        var rango = f.Rango(reloj.GetUtcNow().UtcDateTime, "mes-actual");
        var ventas = await db.Listar(Ventas(rango).GroupBy(v => v.Metodo)
            .Select(g => new { Metodo = g.Key, Cantidad = g.Count(), Total = g.Sum(v => v.Total) }), ct);
        var cobros = await db.Listar(db.Leer<Cobro>().Where(c => c.AnuladoEn == null &&
            c.Fecha >= rango.Inicio && c.Fecha < rango.Fin).GroupBy(c => c.Metodo)
            .Select(g => new { Metodo = g.Key, Monto = g.Sum(c => c.Monto) }), ct);
        var total = ventas.Sum(x => x.Total);
        var q = Enum.GetValues<MetodoPago>().Where(m => m.ToString().Contains(f.Texto, StringComparison.OrdinalIgnoreCase))
            .Select(m =>
            {
                var v = ventas.SingleOrDefault(x => x.Metodo == m);
                return new VentasMetodoDto(m, v?.Cantidad ?? 0, v?.Total ?? 0,
                    total == 0 ? 0 : Redondear((v?.Total ?? 0) * 100 / total), cobros.SingleOrDefault(x => x.Metodo == m)?.Monto ?? 0);
            }).AsQueryable();
        var orden = f.SortBy switch
        {
            "cantidad" => f.Orden(q, x => x.Cantidad),
            "cobros" => f.Orden(q, x => x.Cobros),
            "metodo" => f.Orden(q, x => x.Metodo.ToString()),
            _ => f.Orden(q, x => x.Ventas, true)
        };
        return f.Paginar(orden.ThenBy(x => x.Metodo), q.Count());
    }
}
