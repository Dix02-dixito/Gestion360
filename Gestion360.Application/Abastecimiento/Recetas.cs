using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Abastecimiento;

public sealed record FiltrosRecetas : FiltrosAbastecimiento
{
    public Guid? ProductoId { get; init; }
}
public sealed record DatosInsumo(Guid MateriaPrimaId, decimal Cantidad);
public sealed record DatosReceta(string Nombre, Guid ProductoId, int Rendimiento, List<DatosInsumo> Insumos,
    decimal ManoObra = 0, decimal CostosIndirectos = 0, EstadoRegistro Estado = EstadoRegistro.Activo, byte[]? RowVersion = null);
public sealed record RecetaResumenDto(Guid Id, string Nombre, Guid ProductoId, string Producto, int Rendimiento,
    int NumeroInsumos, EstadoRegistro Estado, byte[] RowVersion);
public sealed record InsumoDto(Guid MateriaPrimaId, string Nombre, UnidadMedida Unidad, decimal Cantidad,
    decimal CostoUnitario, decimal Importe);
public sealed record RecetaDto(Guid Id, string Nombre, Guid ProductoId, string Producto, int Rendimiento,
    decimal ManoObra, decimal CostosIndirectos, List<InsumoDto> Insumos, EstadoRegistro Estado, byte[] RowVersion);
public sealed record DistribucionCostoDto(decimal MaterialesPorcentaje, decimal ManoObraPorcentaje, decimal IndirectosPorcentaje);
public sealed record CosteoDto(decimal CostoMateriales, decimal ManoObra, decimal CostosIndirectos, decimal TotalLote,
    decimal CostoUnitario, decimal Precio, decimal Margen, DistribucionCostoDto Distribucion, List<InsumoDto> Insumos);
public sealed record SimulacionPrecioDto(decimal Precio, decimal CostoUnitario, decimal Margen,
    decimal GananciaUnidad, decimal GananciaLote);
public sealed record DisponibilidadInsumoDto(Guid MateriaPrimaId, string Nombre, UnidadMedida Unidad,
    decimal Necesario, decimal Stock, decimal Faltante, bool Activo);
public sealed record DisponibilidadDto(int Lotes, bool Disponible, int MaximoLotes, List<DisponibilidadInsumoDto> Insumos);
public sealed record ListarRecetas(FiltrosRecetas Filtros) : IRequest<Pagina<RecetaResumenDto>>;
public sealed record VerReceta(Guid Id) : IRequest<RecetaDto>;
public sealed record GuardarReceta(Guid? Id, DatosReceta Datos) : IRequest<RecetaDto>, ITransaccional;
public sealed record CostearReceta(Guid Id) : IRequest<CosteoDto>;
public sealed record SimularPrecio(Guid Id, decimal Precio) : IRequest<SimulacionPrecioDto>;
public sealed record Disponibilidad(Guid Id, int Lotes) : IRequest<DisponibilidadDto>;

internal sealed record Ingrediente(MateriaPrima Materia, decimal Cantidad)
{
    public decimal Importe
    {
        get
        {
            Exigir(Materia.Costo == 0 || Cantidad <= 9999999999999999.99m / Materia.Costo, "insumos", "El costo excede el límite.");
            return CalculoVenta.Redondear(Materia.Costo * Cantidad);
        }
    }
    public InsumoDto Detalle() => new(Materia.Id, Materia.Nombre, Materia.Unidad, Cantidad, Materia.Costo, Importe);
}

internal sealed record FichaProduccion(Receta Receta, Producto Producto, List<Ingrediente> Insumos)
{
    public static async Task<FichaProduccion> Cargar(IDatos db, Guid id, CancellationToken ct)
    {
        var receta = await db.Exigir(db.Consultar<Receta>().Where(x => x.Id == id), ct);
        var producto = await db.Exigir(db.ConArchivados<Producto>().Where(p => p.Id == receta.ProductoId), ct);
        var insumos = await db.Listar(from i in db.Consultar<RecetaInsumo>()
                                      join m in db.ConArchivados<MateriaPrima>() on i.MateriaPrimaId equals m.Id
                                      where i.RecetaId == id && i.Estado == EstadoRegistro.Activo
                                      orderby m.Nombre, m.Id
                                      select new Ingrediente(m, i.Cantidad), ct);
        if (insumos.Count == 0) throw new ErrorApi(409, "La receta no tiene insumos vigentes.");
        return new(receta, producto, insumos);
    }

    public Costeo Calcular()
    {
        var costo = new Costeo(Insumos.Sum(i => i.Importe), Receta.ManoObra, Receta.CostosIndirectos, Receta.Rendimiento);
        Importe(costo.Total, "insumos", true);
        return costo;
    }

    public DisponibilidadDto Consultar(int lotes)
    {
        Exigir(lotes > 0 && (long)Receta.Rendimiento * lotes <= int.MaxValue, "lotes", "Indica un número de lotes válido.");
        var resultados = Insumos.Select(i =>
        {
            var m = i.Materia;
            var necesario = i.Cantidad * lotes;
            var activo = m.Estado == EstadoRegistro.Activo;
            return new DisponibilidadInsumoDto(m.Id, m.Nombre, m.Unidad, necesario, m.Stock,
                Math.Max(0, necesario - (activo ? m.Stock : 0)), activo);
        }).ToList();
        var maximo = Receta.Estado != EstadoRegistro.Activo || Producto.Estado != EstadoRegistro.Activo ? 0 :
            (int)Math.Min(int.MaxValue / Receta.Rendimiento, Insumos.Min(i =>
                i.Materia.Estado == EstadoRegistro.Activo ? decimal.Floor(i.Materia.Stock / i.Cantidad) : 0));
        return new(lotes, lotes <= maximo, maximo, resultados);
    }
}

public sealed class Recetas(IDatos db) : IRequestHandler<ListarRecetas, Pagina<RecetaResumenDto>>,
    IRequestHandler<VerReceta, RecetaDto>, IRequestHandler<GuardarReceta, RecetaDto>,
    IRequestHandler<CostearReceta, CosteoDto>, IRequestHandler<SimularPrecio, SimulacionPrecioDto>,
    IRequestHandler<Disponibilidad, DisponibilidadDto>
{
    public async Task<Pagina<RecetaResumenDto>> Handle(ListarRecetas r, CancellationToken ct)
    {
        var f = r.Filtros;
        f.Validar("nombre", "rendimiento", "createdAt");
        var q = db.Leer<Receta>(f.Estado == EstadoRegistro.Archivado);
        var productos = db.Leer<Producto>(true);
        var insumos = db.Leer<RecetaInsumo>();
        if (f.Estado.HasValue) q = q.Where(x => x.Estado == f.Estado);
        if (f.ProductoId.HasValue) q = q.Where(x => x.ProductoId == f.ProductoId);
        if (f.Texto.Length > 0) q = q.Where(x => x.Nombre.Contains(f.Texto) ||
            productos.Any(p => p.Id == x.ProductoId && p.Nombre.Contains(f.Texto)));
        var orden = f.SortBy switch
        {
            "rendimiento" => f.Orden(q, x => x.Rendimiento),
            "createdAt" => f.Orden(q, x => x.CreatedAt, true),
            _ => f.Orden(q, x => x.Nombre)
        };
        var items = await db.Listar(f.Corte(orden).Select(x => new RecetaResumenDto(x.Id, x.Nombre, x.ProductoId,
            productos.Where(p => p.Id == x.ProductoId).Select(p => p.Nombre).First(), x.Rendimiento,
            insumos.Count(i => i.RecetaId == x.Id), x.Estado, x.RowVersion)), ct);
        return f.Resultado(items, await db.Contar(q, ct));
    }

    public async Task<RecetaDto> Handle(VerReceta r, CancellationToken ct)
    {
        var ficha = await FichaProduccion.Cargar(db, r.Id, ct);
        var x = ficha.Receta;
        return new(x.Id, x.Nombre, x.ProductoId, ficha.Producto.Nombre, x.Rendimiento, x.ManoObra, x.CostosIndirectos,
            ficha.Insumos.Select(i => i.Detalle()).ToList(), x.Estado, x.RowVersion);
    }

    public async Task<RecetaDto> Handle(GuardarReceta r, CancellationToken ct)
    {
        var d = r.Datos;
        Exigir(!string.IsNullOrWhiteSpace(d.Nombre) && d.Nombre.Length <= 240, "nombre", "Indica el nombre de la receta.");
        Exigir(d.Estado != EstadoRegistro.Archivado, "estado", "Usa la operación de archivado.");
        Exigir(d.Rendimiento > 0, "rendimiento", "El rendimiento debe ser positivo.");
        Importe(d.ManoObra, "manoObra", true);
        Importe(d.CostosIndirectos, "costosIndirectos", true);
        if (d.Insumos is not { Count: > 0 and <= 200 } || d.Insumos.Any(i => i == null))
            throw ErrorApi.CampoInvalido("insumos", "Incluye entre 1 y 200 insumos válidos.");
        var ids = d.Insumos.Select(i => i.MateriaPrimaId).ToArray();
        Exigir(ids.Distinct().Count() == ids.Length, "insumos", "Agrupa las cantidades de cada insumo.");
        await db.Activo<Producto>(d.ProductoId, "productoId", ct);
        var materias = (await db.Listar(db.Consultar<MateriaPrima>().Where(m => ids.Contains(m.Id) &&
            m.Estado == EstadoRegistro.Activo), ct)).ToDictionary(m => m.Id);
        var receta = r.Id.HasValue ? await db.Exigir(db.Consultar<Receta>().Where(x => x.Id == r.Id), ct)
            : new Receta { Nombre = d.Nombre };
        if (r.Id.HasValue)
        {
            receta.VerificarVersion(d.RowVersion);
            db.MarcarCambio(receta);
        }
        else db.Agregar(receta);
        receta.ProductoId = d.ProductoId;
        receta.Rendimiento = d.Rendimiento;
        receta.Nombre = d.Nombre.Trim();
        receta.ManoObra = d.ManoObra;
        receta.CostosIndirectos = d.CostosIndirectos;
        receta.Estado = d.Estado;
        var anteriores = (await db.Listar(db.ConArchivados<RecetaInsumo>().Where(i => i.RecetaId == receta.Id), ct))
            .ToDictionary(i => i.MateriaPrimaId);
        foreach (var i in anteriores.Values.Where(i => !ids.Contains(i.MateriaPrimaId))) i.Estado = EstadoRegistro.Archivado;
        decimal costo = d.ManoObra + d.CostosIndirectos;
        for (int i = 0; i < d.Insumos.Count; i++)
        {
            var item = d.Insumos[i];
            if (!materias.TryGetValue(item.MateriaPrimaId, out var materia))
                throw ErrorApi.CampoInvalido($"insumos[{i}].materiaPrimaId", "Selecciona una materia prima activa.");
            MateriasPrimas.Cantidad(item.Cantidad, materia.Unidad, $"insumos[{i}].cantidad");
            costo += new Ingrediente(materia, item.Cantidad).Importe;
            if (!anteriores.TryGetValue(materia.Id, out var relacion))
            {
                relacion = new RecetaInsumo { RecetaId = receta.Id, MateriaPrimaId = materia.Id };
                db.Agregar(relacion);
            }
            relacion.Estado = EstadoRegistro.Activo;
            relacion.Cantidad = item.Cantidad;
        }
        Importe(costo, "insumos", true);
        await db.Guardar(ct);
        return await Handle(new VerReceta(receta.Id), ct);
    }

    public async Task<CosteoDto> Handle(CostearReceta r, CancellationToken ct)
    {
        var ficha = await FichaProduccion.Cargar(db, r.Id, ct);
        var c = ficha.Calcular();
        var precio = ficha.Producto.Precio;
        return new(c.Materiales, c.ManoObra, c.CostosIndirectos, c.Total, c.Unitario, precio, c.Margen(precio),
            new(c.Participacion(c.Materiales), c.Participacion(c.ManoObra), c.Participacion(c.CostosIndirectos)),
            ficha.Insumos.Select(i => i.Detalle()).ToList());
    }

    public async Task<SimulacionPrecioDto> Handle(SimularPrecio r, CancellationToken ct)
    {
        Importe(r.Precio, "precio");
        var c = (await FichaProduccion.Cargar(db, r.Id, ct)).Calcular();
        return new(r.Precio, c.Unitario, c.Margen(r.Precio), c.GananciaUnidad(r.Precio), c.GananciaLote(r.Precio));
    }

    public async Task<DisponibilidadDto> Handle(Disponibilidad r, CancellationToken ct) =>
        (await FichaProduccion.Cargar(db, r.Id, ct)).Consultar(r.Lotes);
}
