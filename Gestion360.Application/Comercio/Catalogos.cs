using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Comercio;

public sealed record FiltrosCatalogo : FiltrosPagina
{
    public EstadoRegistro? Estado { get; init; }
    public TipoCliente? Tipo { get; init; }
}
public sealed record DatosCategoria(string Nombre, string? Descripcion = null, string? Color = null,
    EstadoRegistro Estado = EstadoRegistro.Activo, byte[]? RowVersion = null);
public sealed record CategoriaDto(Guid Id, string Nombre, string? Descripcion, string? Color, EstadoRegistro Estado,
    int Productos, decimal VentasMes, byte[] RowVersion);
public sealed record ListarCategorias(FiltrosCatalogo Filtros) : IRequest<Pagina<CategoriaDto>>;
public sealed record VerCategoria(Guid Id) : IRequest<CategoriaDto>;
public sealed record GuardarCategoria(Guid? Id, DatosCategoria Datos) : IRequest<CategoriaDto>, ITransaccional;
public sealed record DatosCliente(string Nombre, TipoCliente Tipo, string? Telefono = null, string? Correo = null,
    string? Distrito = null, EstadoRegistro Estado = EstadoRegistro.Activo, byte[]? RowVersion = null);
public sealed record ClienteDto(Guid Id, string Nombre, TipoCliente Tipo, string? Telefono, string? Correo, string? Distrito,
    EstadoRegistro Estado, int NumeroCompras, decimal TotalComprado, decimal Deuda, byte[] RowVersion);
public sealed record ListarClientes(FiltrosCatalogo Filtros) : IRequest<Pagina<ClienteDto>>;
public sealed record VerCliente(Guid Id) : IRequest<ClienteDto>;
public sealed record GuardarCliente(Guid? Id, DatosCliente Datos) : IRequest<ClienteDto>, ITransaccional;

public sealed class Catalogos(IDatos db, TimeProvider reloj) : IRequestHandler<ListarCategorias, Pagina<CategoriaDto>>,
    IRequestHandler<VerCategoria, CategoriaDto>, IRequestHandler<GuardarCategoria, CategoriaDto>,
    IRequestHandler<ListarClientes, Pagina<ClienteDto>>, IRequestHandler<VerCliente, ClienteDto>, IRequestHandler<GuardarCliente, ClienteDto>
{
    private IQueryable<CategoriaDto> Categorias(IQueryable<Categoria> q)
    {
        var periodo = Intervalo.Crear(reloj.GetUtcNow().UtcDateTime, "mes-actual", null, null);
        var productos = db.Leer<Producto>();
        var lineas = from d in db.Leer<VentaDetalle>()
                     join p in db.Leer<Producto>(true) on d.ProductoId equals p.Id
                     join v in db.Leer<Venta>() on d.VentaId equals v.Id
                     where v.Situacion != EstadoVenta.Anulada && v.Fecha >= periodo.Inicio && v.Fecha < periodo.Fin
                     select new { p.CategoriaId, d.Total };
        return q.Select(c => new CategoriaDto(c.Id, c.Nombre, c.Descripcion, c.Color, c.Estado,
            productos.Count(p => p.CategoriaId == c.Id), lineas.Where(d => d.CategoriaId == c.Id).Sum(d => d.Total), c.RowVersion));
    }

    public async Task<Pagina<CategoriaDto>> Handle(ListarCategorias r, CancellationToken ct)
    {
        var f = r.Filtros;
        f.Validar("nombre", "createdAt", "estado");
        var q = db.Leer<Categoria>(f.Estado == EstadoRegistro.Archivado);
        if (f.Estado != null) q = q.Where(c => c.Estado == f.Estado);
        if (f.Texto.Length > 0) q = q.Where(c => c.Nombre.Contains(f.Texto));
        var orden = f.SortBy switch
        {
            "createdAt" => f.Orden(q, x => x.CreatedAt, true),
            "estado" => f.Orden(q, x => x.Estado),
            _ => f.Orden(q, x => x.Nombre)
        };
        return f.Resultado(await db.Listar(Categorias(f.Corte(orden)), ct), await db.Contar(q, ct));
    }

    public async Task<CategoriaDto> Handle(VerCategoria r, CancellationToken ct) =>
        await db.Primero(Categorias(db.Leer<Categoria>().Where(x => x.Id == r.Id)), ct) ?? throw ErrorApi.NoExiste();

    private static void Validar(string nombre, EstadoRegistro estado)
    {
        Exigir(!string.IsNullOrWhiteSpace(nombre) && nombre.Length <= 240, "nombre", "Indica un nombre de hasta 240 caracteres.");
        Exigir(estado != EstadoRegistro.Archivado, "estado", "Usa la operación de archivado.");
    }

    public async Task<CategoriaDto> Handle(GuardarCategoria r, CancellationToken ct)
    {
        var d = r.Datos;
        Validar(d.Nombre, d.Estado);
        Exigir(d.Descripcion?.Length is not > 240, "descripcion", "El máximo es de 240 caracteres.");
        Exigir(d.Color == null || System.Text.RegularExpressions.Regex.IsMatch(d.Color, "^#[a-fA-F0-9]{6}$"), "color", "Usa el formato #RRGGBB.");
        var nombre = d.Nombre.Trim();
        Exigir(await db.Contar(db.Leer<Categoria>(true).Where(x => x.Nombre == nombre && x.Id != r.Id), ct) == 0,
            "nombre", "La categoría ya existe.");
        var c = r.Id.HasValue ? await db.Exigir(db.Consultar<Categoria>().Where(x => x.Id == r.Id), ct)
            : new Categoria { Nombre = nombre };
        if (r.Id.HasValue) c.VerificarVersion(d.RowVersion); else db.Agregar(c);
        c.Nombre = nombre;
        c.Descripcion = d.Descripcion;
        c.Color = d.Color;
        c.Estado = d.Estado;
        await db.Guardar(ct);
        return await Handle(new VerCategoria(c.Id), ct);
    }

    private IQueryable<ClienteDto> Clientes(IQueryable<Cliente> q)
    {
        var ventas = db.Leer<Venta>().Where(v => v.Situacion != EstadoVenta.Anulada);
        var pedidos = db.Leer<Pedido>().Where(p => p.Situacion != EstadoPedido.Cancelado && p.Situacion != EstadoPedido.Entregado);
        return q.Select(c => new ClienteDto(c.Id, c.Nombre, c.Tipo, c.Telefono, c.Correo, c.Distrito, c.Estado,
            ventas.Count(v => v.ClienteId == c.Id), ventas.Where(v => v.ClienteId == c.Id).Sum(v => v.Total),
            ventas.Where(v => v.ClienteId == c.Id).Sum(v => v.SaldoPendiente) +
            pedidos.Where(p => p.ClienteId == c.Id).Sum(p => p.SaldoPendiente), c.RowVersion));
    }

    public async Task<Pagina<ClienteDto>> Handle(ListarClientes r, CancellationToken ct)
    {
        var f = r.Filtros;
        f.Validar("nombre", "tipo", "createdAt", "distrito");
        var q = db.Leer<Cliente>(f.Estado == EstadoRegistro.Archivado);
        if (f.Estado != null) q = q.Where(c => c.Estado == f.Estado);
        if (f.Tipo != null) q = q.Where(c => c.Tipo == f.Tipo);
        if (f.Texto.Length > 0) q = q.Where(c => c.Nombre.Contains(f.Texto) || (c.Telefono != null && c.Telefono.Contains(f.Texto)) ||
            (c.Correo != null && c.Correo.Contains(f.Texto)));
        var orden = f.SortBy switch
        {
            "createdAt" => f.Orden(q, x => x.CreatedAt, true),
            "tipo" => f.Orden(q, x => x.Tipo),
            "distrito" => f.Orden(q, x => x.Distrito),
            _ => f.Orden(q, x => x.Nombre)
        };
        return f.Resultado(await db.Listar(Clientes(f.Corte(orden)), ct), await db.Contar(q, ct));
    }

    public async Task<ClienteDto> Handle(VerCliente r, CancellationToken ct) =>
        await db.Primero(Clientes(db.Leer<Cliente>().Where(c => c.Id == r.Id)), ct) ?? throw ErrorApi.NoExiste();

    public async Task<ClienteDto> Handle(GuardarCliente r, CancellationToken ct)
    {
        var d = r.Datos;
        Validar(d.Nombre, d.Estado);
        Exigir(d.Telefono?.Length is not > 30, "telefono", "Teléfono demasiado largo.");
        Exigir(d.Distrito?.Length is not > 240, "distrito", "Distrito demasiado largo.");
        Exigir(d.Correo == null || (d.Correo.Length <= 240 && System.Net.Mail.MailAddress.TryCreate(d.Correo, out _)),
            "correo", "Correo inválido.");
        var c = r.Id.HasValue ? await db.Exigir(db.Consultar<Cliente>().Where(x => x.Id == r.Id), ct)
            : new Cliente { Nombre = d.Nombre.Trim() };
        if (r.Id.HasValue) c.VerificarVersion(d.RowVersion); else db.Agregar(c);
        c.Nombre = d.Nombre.Trim();
        c.Tipo = d.Tipo;
        c.Telefono = d.Telefono;
        c.Correo = d.Correo;
        c.Distrito = d.Distrito;
        c.Estado = d.Estado;
        await db.Guardar(ct);
        return await Handle(new VerCliente(c.Id), ct);
    }
}
