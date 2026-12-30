using Gestion360.Application.Exportaciones;
using FluentValidation;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Comercio;

public enum SituacionStock { Normal, StockBajo, Agotado }

public sealed record FiltrosProductos : FiltrosPagina
{
    public Guid? CategoriaId { get; init; }
    public Guid? ProveedorId { get; init; }
    public EstadoRegistro? Estado { get; init; }
    public SituacionStock? Situacion { get; init; }
}

public sealed record DatosProducto(string Sku, string Nombre, Guid CategoriaId, decimal Costo, decimal Precio,
    Guid? ProveedorId = null, string? Ubicacion = null, string? Descripcion = null, int? StockInicial = null,
    int? StockMinimo = null, EstadoRegistro Estado = EstadoRegistro.Activo, byte[]? RowVersion = null);
public sealed record ProductoDto(Guid Id, string Sku, string Nombre, Guid CategoriaId, string Categoria, Guid? ProveedorId,
    string? Ubicacion, string? Descripcion, decimal Costo, decimal Precio, int StockInicial, int Stock, int StockMinimo,
    SituacionStock Situacion, decimal ValorInventario, EstadoRegistro Estado, Guid? MiniaturaId, byte[] RowVersion);
public sealed record ExistenciasDto(List<ProductoDto> Items, int Page, int PageSize, int TotalItems, int TotalPages,
    decimal ValorTotal, long UnidadesTotales) : IPaginaInforme<ProductoDto>;
public sealed record MesProductoDto(string Mes, int Unidades, decimal Ventas);
public sealed record FichaProductoDto(ProductoDto Producto, int Vendidos30Dias, decimal MargenUnitario, decimal ValorInventario,
    List<MesProductoDto> VentasSeisMeses, Pagina<MovimientoStockDto> Movimientos);
public sealed record ListarProductos(FiltrosProductos Filtros, bool Pos = false) : IRequest<Pagina<ProductoDto>>;
public sealed record Existencias(FiltrosProductos Filtros) : IRequest<ExistenciasDto>;
public sealed record VerProducto(Guid Id, FiltrosMovimientos Filtros) : IRequest<FichaProductoDto>;
public sealed record GuardarProducto(Guid? Id, DatosProducto Datos) : IRequest<ProductoDto>, ITransaccional;
public sealed record FilaProducto(int Fila, string Sku, string Nombre, string Categoria, string? RucProveedor, decimal Costo,
    decimal Precio, int StockInicial, int? StockMinimo, string? Ubicacion, string? Descripcion);
public sealed record PlantillaProductos : IRequest<byte[]>;
public sealed record ImportarProductos(Stream Archivo, long Longitud) : IRequest<ImportacionDto>, ITransaccional;
public sealed record ImportacionDto(int Importados);

public interface IExcelProductos
{
    byte[] Plantilla(List<string> categorias, List<string> proveedores);
    List<FilaProducto> Leer(Stream archivo, CancellationToken ct);
}

public sealed class ProductoValidador : AbstractValidator<DatosProducto>
{
    public ProductoValidador()
    {
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(240);
        RuleFor(x => x.CategoriaId).NotEmpty();
        RuleFor(x => x.Costo).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, true);
        RuleFor(x => x.Precio).GreaterThan(x => x.Costo).WithMessage("El precio debe superar el costo.").PrecisionScale(18, 2, true);
        RuleFor(x => x.StockInicial).GreaterThanOrEqualTo(0);
        RuleFor(x => x.StockMinimo).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Ubicacion).MaximumLength(240);
        RuleFor(x => x.Descripcion).MaximumLength(2000);
        RuleFor(x => x.Estado).NotEqual(EstadoRegistro.Archivado).WithMessage("Utiliza la operación de archivado.");
    }
}

public sealed class Productos(IDatos db, TimeProvider reloj, IExcelProductos excel, IValidator<DatosProducto> validador) :
    IRequestHandler<ListarProductos, Pagina<ProductoDto>>, IRequestHandler<Existencias, ExistenciasDto>,
    IRequestHandler<VerProducto, FichaProductoDto>, IRequestHandler<GuardarProducto, ProductoDto>,
    IRequestHandler<PlantillaProductos, byte[]>, IRequestHandler<ImportarProductos, ImportacionDto>
{
    private IQueryable<Producto> Consulta(FiltrosProductos f, bool pos)
    {
        f.Validar("nombre", "sku", "costo", "precio", "stock", "createdAt");
        var q = db.Leer<Producto>(!pos && f.Estado == EstadoRegistro.Archivado);
        if (pos) q = q.Where(p => p.Estado == EstadoRegistro.Activo && p.Stock > 0);
        else if (f.Estado != null) q = q.Where(p => p.Estado == f.Estado);
        if (f.CategoriaId != null) q = q.Where(p => p.CategoriaId == f.CategoriaId);
        if (f.ProveedorId != null) q = q.Where(p => p.ProveedorId == f.ProveedorId);
        if (f.Texto.Length > 0) q = q.Where(p => p.Nombre.Contains(f.Texto) || p.Sku.Contains(f.Texto));
        return f.Situacion switch
        {
            SituacionStock.Normal => q.Where(p => p.Stock > p.StockMinimo),
            SituacionStock.StockBajo => q.Where(p => p.Stock > 0 && p.Stock <= p.StockMinimo),
            SituacionStock.Agotado => q.Where(p => p.Stock == 0),
            _ => q
        };
    }

    private IQueryable<ProductoDto> Proyectar(IQueryable<Producto> productos)
    {
        var categorias = db.Leer<Categoria>(true);
        var fotos = db.Leer<ProductoImagen>();
        return productos.Select(p => new ProductoDto(p.Id, p.Sku, p.Nombre, p.CategoriaId,
            categorias.Where(c => c.Id == p.CategoriaId).Select(c => c.Nombre).First(), p.ProveedorId, p.Ubicacion,
            p.Descripcion, p.Costo, p.Precio, p.StockInicial, p.Stock, p.StockMinimo,
            p.Stock == 0 ? SituacionStock.Agotado : p.Stock <= p.StockMinimo ? SituacionStock.StockBajo : SituacionStock.Normal,
            p.Stock * p.Costo, p.Estado, fotos.Where(i => i.ProductoId == p.Id && i.Principal)
                .Select(i => (Guid?)i.MiniaturaId).FirstOrDefault(), p.RowVersion));
    }

    private async Task<Pagina<ProductoDto>> PaginaProductos(IQueryable<Producto> q, FiltrosProductos f, CancellationToken ct)
    {
        var orden = f.SortBy switch
        {
            "sku" => f.Orden(q, x => x.Sku),
            "precio" => f.Orden(q, x => (double)x.Precio),
            "costo" => f.Orden(q, x => (double)x.Costo),
            "stock" => f.Orden(q, x => x.Stock),
            "createdAt" => f.Orden(q, x => x.CreatedAt, true),
            _ => f.Orden(q, x => x.Nombre)
        };
        return f.Resultado(await db.Listar(Proyectar(f.Corte(orden)), ct), await db.Contar(q, ct));
    }

    public Task<Pagina<ProductoDto>> Handle(ListarProductos r, CancellationToken ct) =>
        PaginaProductos(Consulta(r.Filtros, r.Pos), r.Filtros, ct);

    public async Task<ExistenciasDto> Handle(Existencias r, CancellationToken ct)
    {
        var q = Consulta(r.Filtros, false);
        var p = await PaginaProductos(q, r.Filtros, ct);
        return new(p.Items, p.Page, p.PageSize, p.TotalItems, p.TotalPages,
            await db.Sumar(q.Select(x => x.Costo * x.Stock), ct), (long)await db.Sumar(q.Select(x => (decimal)x.Stock), ct));
    }

    private async Task<ProductoDto> Buscar(Guid id, CancellationToken ct) =>
        await db.Primero(Proyectar(db.Leer<Producto>().Where(x => x.Id == id)), ct) ?? throw ErrorApi.NoExiste();

    public async Task<FichaProductoDto> Handle(VerProducto r, CancellationToken ct)
    {
        var producto = await Buscar(r.Id, ct);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var inicio = Intervalo.Crear(ahora, "ultimos-6-meses", null, null).Inicio;
        var ventas = await db.Listar(from v in db.Leer<Venta>()
                                     join d in db.Leer<VentaDetalle>() on v.Id equals d.VentaId
                                     where d.ProductoId == r.Id && v.Situacion != EstadoVenta.Anulada && v.Fecha >= inicio && v.Fecha <= ahora
                                     select new { v.Fecha, d.Cantidad, d.Total }, ct);
        var meses = Enumerable.Range(0, 6).Select(i =>
        {
            var fecha = inicio.AddMonths(i);
            var filas = ventas.Where(v => v.Fecha >= fecha && v.Fecha < fecha.AddMonths(1)).ToList();
            return new MesProductoDto(fecha.ToString("yyyy-MM"), filas.Sum(x => x.Cantidad), filas.Sum(x => x.Total));
        }).ToList();
        var movimientos = await Inventario.Listar(db, r.Filtros with { ProductoId = r.Id }, ahora, ct);
        return new(producto, ventas.Where(v => v.Fecha >= ahora.AddDays(-30)).Sum(v => v.Cantidad),
            producto.Precio - producto.Costo, producto.ValorInventario, meses, movimientos);
    }

    private static Producto Nuevo(DatosProducto d, int minimo) => new()
    {
        Sku = d.Sku.Trim().ToUpperInvariant(),
        Nombre = d.Nombre.Trim(),
        CategoriaId = d.CategoriaId,
        ProveedorId = d.ProveedorId,
        StockInicial = d.StockInicial ?? 0,
        StockMinimo = d.StockMinimo ?? minimo,
        Precio = d.Precio,
        Costo = d.Costo,
        Descripcion = d.Descripcion?.Trim(),
        Ubicacion = d.Ubicacion?.Trim(),
        Estado = d.Estado
    };

    public async Task<ProductoDto> Handle(GuardarProducto r, CancellationToken ct)
    {
        var d = r.Datos;
        await validador.ValidateAndThrowAsync(d, ct);
        await db.Activo<Categoria>(d.CategoriaId, "categoriaId", ct);
        if (d.ProveedorId.HasValue) await db.Activo<Proveedor>(d.ProveedorId.Value, "proveedorId", ct);
        var sku = d.Sku.Trim().ToUpperInvariant();
        Exigir(await db.Contar(db.Leer<Producto>(true).Where(p => p.Sku == sku && p.Id != r.Id), ct) == 0, "sku", "El SKU ya está registrado.");
        Producto producto;
        if (!r.Id.HasValue)
        {
            producto = Nuevo(d, (await db.Exigir(db.Consultar<Negocio>(), ct)).StockMinimoPorDefecto);
            db.Agregar(producto);
        }
        else
        {
            producto = await db.Exigir(db.Consultar<Producto>().Where(p => p.Id == r.Id), ct);
            producto.VerificarVersion(d.RowVersion);
            Exigir(d.StockInicial == null || d.StockInicial == producto.StockInicial, "stockInicial", "Utiliza un ajuste de inventario.");
            producto.Sku = sku;
            producto.Nombre = d.Nombre.Trim();
            producto.CategoriaId = d.CategoriaId;
            producto.ProveedorId = d.ProveedorId;
            producto.Precio = d.Precio;
            producto.Costo = d.Costo;
            producto.StockMinimo = d.StockMinimo ?? producto.StockMinimo;
            producto.Ubicacion = d.Ubicacion?.Trim();
            producto.Descripcion = d.Descripcion?.Trim();
            producto.Estado = d.Estado;
        }
        await db.Guardar(ct);
        return await Buscar(producto.Id, ct);
    }

    private IQueryable<Proveedor> ProveedoresConRuc() =>
        db.Leer<Proveedor>().Where(p => p.Estado == EstadoRegistro.Activo && p.Ruc != null);

    public async Task<byte[]> Handle(PlantillaProductos r, CancellationToken ct) =>
        excel.Plantilla(await db.Listar(db.Leer<Categoria>().Where(c => c.Estado == EstadoRegistro.Activo).Select(c => c.Nombre), ct),
            await db.Listar(ProveedoresConRuc().Select(p => p.Ruc!), ct));

    public async Task<ImportacionDto> Handle(ImportarProductos r, CancellationToken ct)
    {
        Exigir(r.Longitud is > 0 and <= 5242880, "archivo", "Sube un archivo XLSX de hasta 5 MB.");
        var filas = excel.Leer(r.Archivo, ct);
        var categorias = (await db.Listar(db.Leer<Categoria>().Where(c => c.Estado == EstadoRegistro.Activo), ct))
            .ToDictionary(c => c.Nombre, c => c.Id, StringComparer.OrdinalIgnoreCase);
        var proveedores = (await db.Listar(ProveedoresConRuc(), ct))
            .ToDictionary(p => p.Ruc!, p => p.Id);
        var claves = filas.Select(f => f.Sku.ToUpperInvariant()).ToArray();
        var skus = (await db.Listar(db.Leer<Producto>(true).Where(p => claves.Contains(p.Sku)).Select(p => p.Sku), ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var minimo = (await db.Exigir(db.Consultar<Negocio>(), ct)).StockMinimoPorDefecto;
        foreach (var fila in filas)
        {
            var campo = $"filas[{fila.Fila}]";
            Exigir(skus.Add(fila.Sku), campo + ".sku", "SKU repetido.");
            Exigir(categorias.TryGetValue(fila.Categoria, out var categoria), campo + ".categoria", "Categoría desconocida.");
            Guid? proveedor = null;
            if (!string.IsNullOrWhiteSpace(fila.RucProveedor))
            {
                Exigir(proveedores.TryGetValue(fila.RucProveedor, out var encontrado), campo + ".rucProveedor", "Proveedor desconocido.");
                proveedor = encontrado;
            }
            var d = new DatosProducto(fila.Sku, fila.Nombre, categoria, fila.Costo, fila.Precio, proveedor, fila.Ubicacion,
                fila.Descripcion, fila.StockInicial, fila.StockMinimo);
            var validacion = await validador.ValidateAsync(d, ct);
            if (!validacion.IsValid) throw ErrorApi.CampoInvalido(campo, validacion.ToString());
            db.Agregar(Nuevo(d, minimo));
        }
        await db.Guardar(ct);
        return new(filas.Count);
    }
}
