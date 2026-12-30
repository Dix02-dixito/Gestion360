using FluentValidation;
using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Abastecimiento;

public record FiltrosAbastecimiento : FiltrosPagina
{
    public EstadoRegistro? Estado { get; init; }
}

public sealed record DatosProveedor(string RazonSocial, string? Rubro = null, string? Contacto = null,
    string? Telefono = null, EstadoRegistro Estado = EstadoRegistro.Activo, byte[]? RowVersion = null) : SolicitudConRuc;
public sealed record ProveedorDto(Guid Id, string RazonSocial, string? Ruc, string? Rubro, string? Contacto,
    string? Telefono, decimal Deuda, EstadoRegistro Estado, byte[] RowVersion);
public sealed record ListarProveedores(FiltrosAbastecimiento Filtros) : IRequest<Pagina<ProveedorDto>>;
public sealed record VerProveedor(Guid Id) : IRequest<ProveedorDto>;
public sealed record GuardarProveedor(Guid? Id, DatosProveedor Datos) : IRequest<ProveedorDto>, ITransaccional;

public sealed class ValidadorProveedor : AbstractValidator<GuardarProveedor>
{
    public ValidadorProveedor()
    {
        RuleFor(x => x.Datos.RazonSocial).NotEmpty().MaximumLength(240).OverridePropertyName("razonSocial");
        RuleFor(x => x.Datos.Ruc).Matches(SolicitudConRuc.Patron).WithMessage("El RUC debe tener 11 dígitos.").OverridePropertyName("ruc");
        RuleFor(x => x.Datos.Rubro).MaximumLength(240).OverridePropertyName("rubro");
        RuleFor(x => x.Datos.Contacto).MaximumLength(240).OverridePropertyName("contacto");
        RuleFor(x => x.Datos.Telefono).MaximumLength(40).OverridePropertyName("telefono");
        RuleFor(x => x.Datos.Estado).NotEqual(EstadoRegistro.Archivado).WithMessage("Usa la operación de archivado.").OverridePropertyName("estado");
    }
}

public sealed class Proveedores(IDatos db) : IRequestHandler<ListarProveedores, Pagina<ProveedorDto>>,
    IRequestHandler<VerProveedor, ProveedorDto>, IRequestHandler<GuardarProveedor, ProveedorDto>
{
    private IQueryable<ProveedorDto> Proyectar(IQueryable<Proveedor> q)
    {
        var deudas = from d in db.Leer<CuentaPorPagar>()
                     join c in db.Leer<Compra>() on d.CompraId equals c.Id
                     where c.Situacion == EstadoCompra.Registrada && d.Estado == EstadoRegistro.Activo
                     select new { c.ProveedorId, d.SaldoPendiente };
        return q.Select(p => new ProveedorDto(p.Id, p.RazonSocial, p.Ruc, p.Rubro, p.Contacto, p.Telefono,
            deudas.Where(d => d.ProveedorId == p.Id).Sum(d => d.SaldoPendiente), p.Estado, p.RowVersion));
    }

    public async Task<Pagina<ProveedorDto>> Handle(ListarProveedores r, CancellationToken ct)
    {
        var f = r.Filtros;
        f.Validar("razonSocial", "ruc", "estado", "createdAt");
        var q = db.Leer<Proveedor>(f.Estado == EstadoRegistro.Archivado);
        if (f.Estado.HasValue) q = q.Where(p => p.Estado == f.Estado);
        if (f.Texto.Length > 0) q = q.Where(p => p.RazonSocial.Contains(f.Texto) || p.Ruc != null && p.Ruc.Contains(f.Texto) ||
            p.Contacto != null && p.Contacto.Contains(f.Texto));
        var orden = f.SortBy switch
        {
            "ruc" => f.Orden(q, p => p.Ruc),
            "estado" => f.Orden(q, p => p.Estado),
            "createdAt" => f.Orden(q, p => p.CreatedAt, true),
            _ => f.Orden(q, p => p.RazonSocial)
        };
        return f.Resultado(await db.Listar(Proyectar(f.Corte(orden)), ct), await db.Contar(q, ct));
    }

    public async Task<ProveedorDto> Handle(VerProveedor r, CancellationToken ct) =>
        await db.Primero(Proyectar(db.Leer<Proveedor>().Where(p => p.Id == r.Id)), ct) ?? throw ErrorApi.NoExiste();

    public async Task<ProveedorDto> Handle(GuardarProveedor r, CancellationToken ct)
    {
        var d = r.Datos;
        var p = r.Id.HasValue ? await db.Exigir(db.Consultar<Proveedor>().Where(x => x.Id == r.Id), ct)
            : new Proveedor { RazonSocial = d.RazonSocial };
        if (r.Id.HasValue) p.VerificarVersion(d.RowVersion);
        if (d.Ruc != null && await db.Contar(db.Leer<Proveedor>(true).Where(x => x.Ruc == d.Ruc && x.Id != p.Id), ct) > 0)
            throw new ErrorApi(409, "Ya existe un proveedor con este RUC, incluso entre los archivados.");
        p.RazonSocial = d.RazonSocial.Trim();
        if (d.RucEnviado) p.Ruc = d.Ruc;
        p.Rubro = d.Rubro?.Trim();
        p.Contacto = d.Contacto?.Trim();
        p.Telefono = d.Telefono?.Trim();
        p.Estado = d.Estado;
        if (!r.Id.HasValue) db.Agregar(p);
        await db.Guardar(ct);
        return await Handle(new VerProveedor(p.Id), ct);
    }
}

public sealed record FiltrosMaterias : FiltrosAbastecimiento
{
    public Guid? ProveedorId { get; init; }
    public UnidadMedida? Unidad { get; init; }
    public bool? BajoMinimo { get; init; }
}
public sealed record DatosMateriaPrima(string Nombre, UnidadMedida? Unidad, decimal Costo, decimal? Stock = null,
    decimal StockMinimo = 0, Guid? ProveedorId = null, EstadoRegistro Estado = EstadoRegistro.Activo, byte[]? RowVersion = null);
public sealed record MateriaPrimaDto(Guid Id, string Nombre, UnidadMedida Unidad, decimal Costo, decimal Stock,
    decimal StockMinimo, Guid? ProveedorId, string? Proveedor, EstadoRegistro Estado, byte[] RowVersion);
public sealed record ListarMaterias(FiltrosMaterias Filtros) : IRequest<Pagina<MateriaPrimaDto>>;
public sealed record VerMateria(Guid Id) : IRequest<MateriaPrimaDto>;
public sealed record GuardarMateria(Guid? Id, DatosMateriaPrima Datos) : IRequest<MateriaPrimaDto>, ITransaccional;

public sealed class MateriasPrimas(IDatos db, TimeProvider reloj) : IRequestHandler<ListarMaterias, Pagina<MateriaPrimaDto>>,
    IRequestHandler<VerMateria, MateriaPrimaDto>, IRequestHandler<GuardarMateria, MateriaPrimaDto>
{
    private IQueryable<MateriaPrimaDto> Proyectar(IQueryable<MateriaPrima> q)
    {
        var proveedores = db.Leer<Proveedor>(true);
        return q.Select(m => new MateriaPrimaDto(m.Id, m.Nombre, m.Unidad, m.Costo, m.Stock, m.StockMinimo,
            m.ProveedorId, proveedores.Where(x => x.Id == m.ProveedorId).Select(x => x.RazonSocial).FirstOrDefault(),
            m.Estado, m.RowVersion));
    }

    public async Task<Pagina<MateriaPrimaDto>> Handle(ListarMaterias r, CancellationToken ct)
    {
        var f = r.Filtros;
        f.Validar("nombre", "costo", "stock", "stockMinimo", "createdAt");
        var q = db.Leer<MateriaPrima>(f.Estado == EstadoRegistro.Archivado);
        if (f.Estado.HasValue) q = q.Where(m => m.Estado == f.Estado);
        if (f.ProveedorId.HasValue) q = q.Where(m => m.ProveedorId == f.ProveedorId);
        if (f.Unidad.HasValue) q = q.Where(m => m.Unidad == f.Unidad);
        if (f.BajoMinimo.HasValue) q = q.Where(m => (m.Stock <= m.StockMinimo) == f.BajoMinimo);
        if (f.Texto.Length > 0) q = q.Where(m => m.Nombre.Contains(f.Texto));
        var orden = f.SortBy switch
        {
            "costo" => f.Orden(q, x => (double)x.Costo),
            "stock" => f.Orden(q, x => (double)x.Stock),
            "stockMinimo" => f.Orden(q, x => (double)x.StockMinimo),
            "createdAt" => f.Orden(q, x => x.CreatedAt, true),
            _ => f.Orden(q, x => x.Nombre)
        };
        return f.Resultado(await db.Listar(Proyectar(f.Corte(orden)), ct), await db.Contar(q, ct));
    }

    public async Task<MateriaPrimaDto> Handle(VerMateria r, CancellationToken ct) =>
        await db.Primero(Proyectar(db.Leer<MateriaPrima>().Where(x => x.Id == r.Id)), ct) ?? throw ErrorApi.NoExiste();

    internal static void Cantidad(decimal valor, UnidadMedida unidad, string campo, bool admiteCero = false)
    {
        Exigir(valor >= (admiteCero ? 0 : 0.01m) && valor <= 9999999999999999.99m &&
            valor == decimal.Round(valor, unidad == UnidadMedida.und ? 0 : 2), campo,
            unidad == UnidadMedida.und ? "Indica una cantidad válida en unidades enteras." : "Indica una cantidad válida de hasta dos decimales.");
    }

    public async Task<MateriaPrimaDto> Handle(GuardarMateria r, CancellationToken ct)
    {
        var d = r.Datos;
        Exigir(!string.IsNullOrWhiteSpace(d.Nombre) && d.Nombre.Length <= 240, "nombre", "Indica el nombre de la materia prima.");
        var unidad = d.Unidad ?? throw ErrorApi.CampoInvalido("unidad", "Selecciona una unidad de medida.");
        Exigir(d.Estado != EstadoRegistro.Archivado, "estado", "Usa la operación de archivado.");
        Importe(d.Costo, "costo", true);
        Cantidad(d.StockMinimo, unidad, "stockMinimo", true);
        if (d.Stock.HasValue) Cantidad(d.Stock.Value, unidad, "stock", true);
        if (d.ProveedorId.HasValue) await db.Activo<Proveedor>(d.ProveedorId.Value, "proveedorId", ct);
        var m = r.Id.HasValue ? await db.Exigir(db.Consultar<MateriaPrima>().Where(x => x.Id == r.Id), ct)
            : new MateriaPrima { Nombre = d.Nombre, StockInicial = d.Stock ?? 0, Unidad = unidad };
        if (r.Id.HasValue)
        {
            m.VerificarVersion(d.RowVersion);
            if (m.Unidad != unidad && (m.Stock != 0 ||
                await db.Contar(db.Leer<MovimientoInventario>().Where(x => x.MateriaPrimaId == m.Id), ct) > 0 ||
                await db.Contar(db.Leer<RecetaInsumo>(true).Where(x => x.MateriaPrimaId == m.Id), ct) > 0))
                throw new ErrorApi(409, "No se puede cambiar la unidad de un insumo con existencias, movimientos o recetas.");
        }
        else db.Agregar(m);
        m.Nombre = d.Nombre.Trim();
        m.Unidad = unidad;
        m.Costo = d.Costo;
        m.StockMinimo = d.StockMinimo;
        m.ProveedorId = d.ProveedorId;
        m.Estado = d.Estado;
        if (d.Stock is decimal stock && stock != m.Stock)
        {
            var delta = stock - m.Stock;
            var ajuste = new AjusteInventario
            {
                MateriaPrimaId = m.Id,
                Aumentar = delta > 0,
                Cantidad = Math.Abs(delta),
                Motivo = MotivoAjuste.ConteoFisico,
                Fecha = reloj.GetUtcNow().UtcDateTime
            };
            db.Agregar(ajuste);
            db.Stock(m, delta, delta > 0 ? TipoMovimientoInventario.AjustePositivo : TipoMovimientoInventario.AjusteNegativo,
                ajuste.Fecha, ajuste: ajuste.Id);
        }
        await db.Guardar(ct);
        return await Handle(new VerMateria(m.Id), ct);
    }
}
