using Gestion360.Application.Exportaciones;
using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Domain.CalculoVenta;

namespace Gestion360.Application.Finanzas;

public record FiltrosRendimiento : FiltrosReporte
{
    public Guid? CategoriaId { get; init; }
    public Guid? ProductoId { get; init; }
    public ClaseAbc? Clasificacion { get; init; }
}
public sealed record RendimientoProductos : FiltrosRendimiento, IRequest<RendimientoProductosDto>;
public sealed record Recomendaciones : FiltrosRendimiento, IRequest<Pagina<RecomendacionDto>>
{
    public AccionInventario? Accion { get; init; }
}
public sealed record ProductoRendimientoDto(Guid ProductoId, string Sku, string Nombre, Guid CategoriaId, long Unidades,
    decimal Ventas, decimal Costo, decimal Ganancia, decimal Margen, decimal? Rotacion, ClaseAbc Clasificacion,
    int Stock, int StockMinimo, int Ventas30Dias, long Unidades30Dias, decimal? DiasParaAgotar, decimal MontoInmovilizado);
public sealed record PuntoMargenDto(Guid ProductoId, string Nombre, long Unidades, decimal Margen, ClaseAbc Clasificacion);
public sealed record RendimientoProductosDto(List<ProductoRendimientoDto> Items, int Page, int PageSize, int TotalItems,
    int TotalPages, List<PuntoMargenDto> MargenVsUnidades) : IPaginaInforme<ProductoRendimientoDto>;
public sealed record RecomendacionDto(Guid ProductoId, string Sku, string Nombre, AccionInventario Accion, string Motivo,
    int Stock, decimal? DiasParaAgotar, long UnidadesSugeridas, decimal MontoInmovilizado);

public sealed class Rendimiento(IDatos db, TimeProvider reloj) : IRequestHandler<RendimientoProductos, RendimientoProductosDto>,
    IRequestHandler<Recomendaciones, Pagina<RecomendacionDto>>
{
    private async Task<List<ProductoRendimientoDto>> Analizar(FiltrosRendimiento f, bool soloActivos, CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var rango = f.Rango(ahora, "mes-actual");
        var corte = rango.Fin < ahora ? rango.Fin : ahora.AddTicks(1);
        var treinta = corte.AddDays(-30);
        var inicio = treinta < rango.Inicio ? treinta : rango.Inicio;
        var productos = await db.Listar(db.Leer<Producto>(true).Select(p =>
            new { p.Id, p.Nombre, p.Sku, p.CategoriaId, p.Estado, p.Stock, p.StockMinimo, p.Costo }), ct);
        var ventas = db.Leer<Venta>().Where(v => v.Situacion != EstadoVenta.Anulada && v.Fecha >= inicio && v.Fecha < corte);
        var detalle = (await db.Listar(from l in db.Leer<VentaDetalle>()
                                       join v in ventas on l.VentaId equals v.Id
                                       select new { l.ProductoId, l.VentaId, v.Fecha, l.Cantidad, l.Total, l.CostoUnitario }, ct))
                                       .ToLookup(x => x.ProductoId);
        var devoluciones = (await AjusteVenta.Cargar(db, new(inicio, corte), ct)).ToLookup(d => d.ProductoId);
        var cambios = (await db.Listar(db.Leer<MovimientoInventario>().Where(m => m.ProductoId != null && m.Fecha >= rango.Inicio)
            .GroupBy(m => m.ProductoId!.Value).Select(g => new
            {
                Id = g.Key,
                DesdeInicio = g.Sum(m => m.Cantidad),
                DesdeFin = g.Sum(m => m.Fecha >= rango.Fin ? m.Cantidad : 0m)
            }), ct)).ToDictionary(x => x.Id);
        var activos = productos.Where(p => p.Estado == EstadoRegistro.Activo).Select(p => p.Id).ToHashSet();
        var filas = new List<ProductoRendimientoDto>();
        foreach (var p in productos)
        {
            var lineas = detalle[p.Id].Where(x => rango.Incluye(x.Fecha)).ToList();
            var ajustes = devoluciones[p.Id].Where(x => rango.Incluye(x.Fecha)).ToList();
            if (p.Estado == EstadoRegistro.Archivado && lineas.Count == 0 && ajustes.Count == 0) continue;
            var unidades = lineas.Sum(x => (long)x.Cantidad) - ajustes.Sum(x => (long)x.UnidadesDevueltas);
            var monto = lineas.Sum(x => x.Total) - ajustes.Sum(x => x.Monto);
            var costo = lineas.Sum(x => x.CostoUnitario * x.Cantidad) + ajustes.Sum(x => x.AjusteCosto);
            var recientes = detalle[p.Id].Where(x => x.Fecha >= treinta).ToList();
            var ritmo = Math.Max(0, recientes.Sum(x => (long)x.Cantidad) -
                devoluciones[p.Id].Where(x => x.Fecha >= treinta).Sum(x => (long)x.UnidadesDevueltas));
            var operaciones = recientes.Select(x => x.VentaId).Distinct().Count();
            var movimiento = cambios.GetValueOrDefault(p.Id);
            var inicial = p.Stock - (movimiento?.DesdeInicio ?? 0);
            var stock = (int)(p.Stock - (movimiento?.DesdeFin ?? 0));
            var promedio = (inicial + stock) / 2m;
            filas.Add(new(p.Id, p.Sku, p.Nombre, p.CategoriaId, unidades, monto, costo, monto - costo,
                monto > 0 ? Redondear((monto - costo) / monto * 100) : 0, promedio <= 0 ? null : Redondear(unidades / promedio),
                ClaseAbc.C, stock, p.StockMinimo, operaciones, ritmo, ritmo == 0 ? null : Redondear(stock * 30m / ritmo),
                operaciones < 10 ? Math.Max(stock, 0) * p.Costo : 0));
        }

        // La clasificación no cambia al buscar un SKU, filtrar una categoría o cambiar de página.
        var baseAbc = filas.Sum(x => Math.Max(0, x.Ventas));
        decimal acumulado = 0;
        var resultado = new List<ProductoRendimientoDto>();
        foreach (var fila in filas.OrderByDescending(x => x.Ventas).ThenBy(x => x.Sku, StringComparer.Ordinal))
        {
            var grupo = AnalisisInventario.Clasificar(fila.Ventas, acumulado, baseAbc);
            acumulado += Math.Max(0, fila.Ventas);
            if (soloActivos && !activos.Contains(fila.ProductoId) || f.Clasificacion.HasValue && f.Clasificacion != grupo ||
                f.ProductoId.HasValue && f.ProductoId != fila.ProductoId ||
                f.CategoriaId.HasValue && f.CategoriaId != fila.CategoriaId ||
                f.Texto.Length > 0 && !fila.Nombre.Contains(f.Texto, StringComparison.OrdinalIgnoreCase) &&
                    !fila.Sku.Contains(f.Texto, StringComparison.OrdinalIgnoreCase)) continue;
            resultado.Add(fila with { Clasificacion = grupo });
        }
        return resultado;
    }

    public async Task<RendimientoProductosDto> Handle(RendimientoProductos f, CancellationToken ct)
    {
        f.Validar("sku", "nombre", "unidades", "ventas", "ganancia", "margen", "rotacion", "clasificacion", "stock");
        var filas = await Analizar(f, false, ct);
        var q = filas.AsQueryable();
        var orden = f.SortBy switch
        {
            "sku" => f.Orden(q, x => x.Sku),
            "nombre" => f.Orden(q, x => x.Nombre),
            "unidades" => f.Orden(q, x => x.Unidades, true),
            "ganancia" => f.Orden(q, x => x.Ganancia, true),
            "margen" => f.Orden(q, x => x.Margen, true),
            "rotacion" => f.Orden(q, x => x.Rotacion, true),
            "clasificacion" => f.Orden(q, x => x.Clasificacion),
            "stock" => f.Orden(q, x => x.Stock),
            _ => f.Orden(q, x => x.Ventas, true)
        };
        var pagina = f.Paginar(orden.ThenBy(x => x.Sku), filas.Count);
        return new(pagina.Items, pagina.Page, pagina.PageSize, pagina.TotalItems, pagina.TotalPages,
            filas.Select(x => new PuntoMargenDto(x.ProductoId, x.Nombre, x.Unidades, x.Margen, x.Clasificacion)).ToList());
    }

    public async Task<Pagina<RecomendacionDto>> Handle(Recomendaciones f, CancellationToken ct)
    {
        f.Validar("nombre", "accion", "stock", "diasParaAgotar", "montoInmovilizado");
        var sugerencias = new List<RecomendacionDto>();
        foreach (var p in await Analizar(f, true, ct))
        {
            var accion = AnalisisInventario.Recomendar(p.Stock, p.StockMinimo, p.Unidades30Dias, p.Ventas30Dias);
            if (accion == null || f.Accion.HasValue && f.Accion != accion) continue;
            var reponer = accion == AccionInventario.Reponer;
            var motivo = reponer ? "Stock bajo el mínimo o con cobertura de hasta siete días." :
                "Menos de diez ventas en treinta días y existencias superiores a la demanda.";
            var objetivo = Math.Max(p.Unidades30Dias, p.StockMinimo);
            var unidades = reponer ? Math.Max(1, objetivo - p.Stock) : p.Stock - objetivo;
            sugerencias.Add(new(p.ProductoId, p.Sku, p.Nombre, accion.Value, motivo, p.Stock, p.DiasParaAgotar,
                unidades, p.MontoInmovilizado));
        }
        var q = sugerencias.AsQueryable();
        var orden = f.SortBy switch
        {
            "nombre" => f.Orden(q, x => x.Nombre),
            "stock" => f.Orden(q, x => x.Stock),
            "diasParaAgotar" => f.Orden(q, x => x.DiasParaAgotar),
            "montoInmovilizado" => f.Orden(q, x => x.MontoInmovilizado, true),
            _ => f.Orden(q, x => x.Accion)
        };
        return f.Paginar(orden.ThenBy(x => x.Sku), sugerencias.Count);
    }
}
