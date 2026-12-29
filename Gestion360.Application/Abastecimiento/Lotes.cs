using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Abastecimiento;

public sealed record CrearLote(Guid RecetaId, int NumeroLotes, string Responsable, DateTimeOffset? Fecha = null,
    int? UnidadesObtenidas = null, int Desperdicio = 0, string? Motivo = null) : IRequest<LoteDto>, ITransaccional;
public sealed record ResultadoLote(int? UnidadesObtenidas, int Desperdicio = 0, string? Motivo = null, byte[]? RowVersion = null);
public sealed record TerminarLote(Guid Id, ResultadoLote Resultado) : IRequest<LoteDto>, ITransaccional;
public sealed record VerLote(Guid Id) : IRequest<LoteDto>;
public sealed record ListarLotes : FiltrosFecha, IRequest<Pagina<LoteResumenDto>>
{
    public Guid? RecetaId { get; init; }
    public Guid? ProductoId { get; init; }
    public EstadoLote? Estado { get; init; }
}
public sealed record LoteResumenDto(Guid Id, Guid RecetaId, string Receta, Guid ProductoId, string Producto,
    string Responsable, DateTime Fecha, int NumeroLotes, int UnidadesPlanificadas, int UnidadesObtenidas,
    int Desperdicio, decimal RendimientoPorcentaje, decimal CostoTotal, EstadoLote Estado, byte[] RowVersion);
public sealed record ConsumoDto(Guid MateriaPrimaId, string Nombre, UnidadMedida Unidad, decimal Cantidad, decimal CostoUnitario);
public sealed record LoteDto(Guid Id, Guid RecetaId, string Receta, Guid ProductoId, string Producto, string Responsable,
    DateTime Fecha, int NumeroLotes, int UnidadesPlanificadas, int UnidadesObtenidas, int Desperdicio,
    decimal RendimientoPorcentaje, decimal CostoTotal, EstadoLote Estado, byte[] RowVersion, string? Motivo,
    DateTime? TerminadoEn, decimal? CostoMateriales, decimal? ManoObra, decimal? CostosIndirectos,
    decimal? CostoUnitarioReal, List<ConsumoDto> Consumos);

public sealed class Lotes(IDatos db, TimeProvider reloj) : IRequestHandler<CrearLote, LoteDto>, IRequestHandler<TerminarLote, LoteDto>,
    IRequestHandler<VerLote, LoteDto>, IRequestHandler<ListarLotes, Pagina<LoteResumenDto>>
{
    private static decimal Rendimiento(LoteProduccion x) => CalculoVenta.Redondear(100m * x.UnidadesObtenidas / x.UnidadesPlanificadas);

    public async Task<Pagina<LoteResumenDto>> Handle(ListarLotes f, CancellationToken ct)
    {
        f.Validar("fecha", "estado", "responsable", "unidadesPlanificadas", "unidadesObtenidas", "costoTotal");
        var rango = f.Fechas(reloj.GetUtcNow().UtcDateTime);
        var q = db.Leer<LoteProduccion>().Where(l => l.Fecha >= rango.Inicio && l.Fecha < rango.Fin);
        if (f.RecetaId.HasValue) q = q.Where(l => l.RecetaId == f.RecetaId);
        if (f.ProductoId.HasValue) q = q.Where(l => l.ProductoId == f.ProductoId);
        if (f.Estado.HasValue) q = q.Where(l => l.Situacion == f.Estado);
        if (f.Texto.Length > 0) q = q.Where(l => l.Responsable.Contains(f.Texto) || l.NombreReceta!.Contains(f.Texto) ||
            l.NombreProducto!.Contains(f.Texto));
        var orden = f.SortBy switch
        {
            "estado" => f.Orden(q, x => x.Situacion),
            "responsable" => f.Orden(q, x => x.Responsable),
            "unidadesPlanificadas" => f.Orden(q, x => x.UnidadesPlanificadas),
            "unidadesObtenidas" => f.Orden(q, x => x.UnidadesObtenidas),
            "costoTotal" => f.Orden(q, x => (double)x.CostoTotal),
            _ => f.Orden(q, x => x.Fecha, true)
        };
        var items = await db.Listar(f.Corte(orden), ct);
        return f.Resultado(items.Select(x => new LoteResumenDto(x.Id, x.RecetaId, x.NombreReceta!, x.ProductoId!.Value,
            x.NombreProducto!, x.Responsable, x.Fecha, x.NumeroLotes, x.UnidadesPlanificadas, x.UnidadesObtenidas,
            x.Desperdicio, Rendimiento(x), x.CostoTotal, x.Situacion, x.RowVersion)).ToList(), await db.Contar(q, ct));
    }

    public async Task<LoteDto> Handle(VerLote r, CancellationToken ct)
    {
        var l = await db.Exigir(db.Leer<LoteProduccion>().Where(x => x.Id == r.Id), ct);
        var consumos = await db.Listar(from mov in db.Leer<MovimientoInventario>()
                                       join m in db.Leer<MateriaPrima>(true) on mov.MateriaPrimaId equals m.Id
                                       where mov.LoteId == l.Id && mov.Tipo == TipoMovimientoInventario.ConsumoProduccion
                                       orderby m.Nombre
                                       select new ConsumoDto(m.Id, m.Nombre, m.Unidad, -mov.Cantidad, mov.CostoUnitario), ct);
        return new(l.Id, l.RecetaId, l.NombreReceta!, l.ProductoId!.Value, l.NombreProducto!, l.Responsable, l.Fecha,
            l.NumeroLotes, l.UnidadesPlanificadas, l.UnidadesObtenidas, l.Desperdicio, Rendimiento(l), l.CostoTotal, l.Situacion,
            l.RowVersion, l.Motivo, l.TerminadoEn, l.CostoMateriales, l.ManoObra, l.CostosIndirectos,
            l.UnidadesObtenidas == 0 ? null : CalculoVenta.Redondear(l.CostoTotal / l.UnidadesObtenidas), consumos);
    }

    public async Task<LoteDto> Handle(CrearLote r, CancellationToken ct)
    {
        Exigir(!string.IsNullOrWhiteSpace(r.Responsable) && r.Responsable.Length <= 240, "responsable", "Indica el responsable del lote.");
        Exigir(r.UnidadesObtenidas.HasValue || r.Desperdicio == 0 && string.IsNullOrWhiteSpace(r.Motivo),
            "unidadesObtenidas", "Indica la producción real al declarar desperdicio o motivo.");
        var fecha = r.Fecha?.UtcDateTime ?? reloj.GetUtcNow().UtcDateTime;
        Exigir(fecha.Year is >= 2 and <= 9998, "fecha", "Fecha de producción fuera de rango.");
        var ficha = await FichaProduccion.Cargar(db, r.RecetaId, ct);
        var disponibilidad = ficha.Consultar(r.NumeroLotes);
        Exigir(ficha.Receta.Estado == EstadoRegistro.Activo && ficha.Producto.Estado == EstadoRegistro.Activo,
            "recetaId", "La receta y su producto final deben estar activos.");
        Exigir(disponibilidad.Disponible, "numeroLotes", $"Insumos insuficientes. Se pueden producir {disponibilidad.MaximoLotes} lotes.");
        var costo = ficha.Calcular();
        Importe(costo.Total * r.NumeroLotes, "numeroLotes", true);
        var lote = new LoteProduccion
        {
            RecetaId = r.RecetaId,
            ProductoId = ficha.Producto.Id,
            NombreReceta = ficha.Receta.Nombre,
            NombreProducto = ficha.Producto.Nombre,
            NumeroLotes = r.NumeroLotes,
            Fecha = fecha,
            Responsable = r.Responsable.Trim(),
            UnidadesPlanificadas = ficha.Receta.Rendimiento * r.NumeroLotes,
            Situacion = EstadoLote.EnProceso,
            CostoMateriales = costo.Materiales * r.NumeroLotes,
            ManoObra = costo.ManoObra * r.NumeroLotes,
            CostosIndirectos = costo.CostosIndirectos * r.NumeroLotes,
            CostoTotal = costo.Total * r.NumeroLotes
        };
        db.MarcarCambio(ficha.Receta);
        db.Agregar(lote);
        foreach (var i in ficha.Insumos)
            db.Stock(i.Materia, -i.Cantidad * r.NumeroLotes, TipoMovimientoInventario.ConsumoProduccion, fecha, lote: lote.Id);
        if (r.UnidadesObtenidas.HasValue)
            Completar(lote, ficha.Producto, new(r.UnidadesObtenidas, r.Desperdicio, r.Motivo), fecha);
        else db.MarcarCambio(ficha.Producto);
        await db.Guardar(ct);
        return await Handle(new VerLote(lote.Id), ct);
    }

    public async Task<LoteDto> Handle(TerminarLote r, CancellationToken ct)
    {
        var lote = await db.Exigir(db.Consultar<LoteProduccion>().Where(l => l.Id == r.Id), ct);
        lote.VersionSiEnviada(r.Resultado.RowVersion);
        if (lote.Situacion != EstadoLote.EnProceso) throw new ErrorApi(409, "El lote ya terminó.");
        var producto = await db.Activo<Producto>(lote.ProductoId!.Value, "productoId", ct);
        var fecha = reloj.GetUtcNow().UtcDateTime;
        Exigir(fecha >= lote.Fecha, "fecha", "La fecha de inicio es posterior al cierre.");
        Completar(lote, producto, r.Resultado, fecha);
        await db.Guardar(ct);
        return await Handle(new VerLote(lote.Id), ct);
    }

    private void Completar(LoteProduccion lote, Producto producto, ResultadoLote r, DateTime fecha)
    {
        var unidades = r.UnidadesObtenidas ?? throw ErrorApi.CampoInvalido("unidadesObtenidas", "Indica las unidades terminadas.");
        Exigir(unidades >= 0, "unidadesObtenidas", "La producción no puede ser negativa.");
        Exigir(r.Desperdicio >= 0 && r.Desperdicio <= lote.UnidadesPlanificadas, "desperdicio", "Desperdicio fuera de rango.");
        Exigir(r.Motivo?.Length is not > 240 && (unidades > 0 && r.Desperdicio == 0 || !string.IsNullOrWhiteSpace(r.Motivo)),
            "motivo", "Indica el motivo del desperdicio o de la producción nula en hasta 240 caracteres.");
        lote.UnidadesObtenidas = unidades;
        lote.Desperdicio = r.Desperdicio;
        lote.Motivo = r.Motivo?.Trim();
        lote.Situacion = EstadoLote.Terminado;
        lote.TerminadoEn = fecha;
        if (unidades > 0)
            db.Stock(producto, unidades, TipoMovimientoInventario.EntradaProduccion, fecha, lote: lote.Id,
                costo: CalculoVenta.Redondear(lote.CostoTotal / unidades));
    }
}
