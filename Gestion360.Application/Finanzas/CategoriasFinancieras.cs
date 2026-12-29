using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Finanzas;

public sealed record ListarCategoriasFinancieras : FiltrosPagina, IRequest<Pagina<CategoriaFinancieraDto>>
{
    public TipoMovimiento? Tipo { get; init; }
    public EstadoRegistro? Estado { get; init; }
}
public sealed record DatosCategoriaFinanciera(string Nombre, TipoMovimiento? Tipo,
    EstadoRegistro Estado = EstadoRegistro.Activo, byte[]? RowVersion = null);
public sealed record CategoriaFinancieraDto(Guid Id, string Nombre, TipoMovimiento Tipo, EstadoRegistro Estado,
    decimal AcumuladoMes, decimal ParticipacionPorcentaje, byte[] RowVersion);
public sealed record VerCategoriaFinanciera(Guid Id) : IRequest<CategoriaFinancieraDto>;
public sealed record GuardarCategoriaFinanciera(Guid? Id, DatosCategoriaFinanciera Datos) : IRequest<CategoriaFinancieraDto>, ITransaccional;

public sealed class CategoriasFinancieras(IDatos db, TimeProvider reloj) :
    IRequestHandler<ListarCategoriasFinancieras, Pagina<CategoriaFinancieraDto>>,
    IRequestHandler<VerCategoriaFinanciera, CategoriaFinancieraDto>,
    IRequestHandler<GuardarCategoriaFinanciera, CategoriaFinancieraDto>
{
    private async Task<List<CategoriaFinancieraDto>> Proyectar(IQueryable<CategoriaFinanciera> q, CancellationToken ct)
    {
        var filas = await db.Listar(q, ct);
        if (filas.Count == 0) return [];
        var mes = Intervalo.Crear(reloj.GetUtcNow().UtcDateTime, "mes-actual", null, null);
        var sumas = await db.Listar(db.Leer<MovimientoFinanciero>().Where(m => m.Espacio == Espacio.Negocio &&
            m.Fecha >= mes.Inicio && m.Fecha < mes.Fin && m.AnuladoEn == null && m.Origen != OrigenMovimiento.Anulacion &&
            m.Origen != OrigenMovimiento.Transferencia && m.CategoriaFinancieraId != null)
            .GroupBy(m => new { Id = m.CategoriaFinancieraId!.Value, m.Tipo })
            .Select(g => new { g.Key.Id, g.Key.Tipo, Total = g.Sum(m => m.Monto) }), ct);
        var denominadores = sumas.GroupBy(x => x.Tipo).ToDictionary(g => g.Key, g => g.Sum(x => x.Total));
        var importes = sumas.ToDictionary(x => (x.Id, x.Tipo), x => x.Total);
        return filas.Select(c =>
        {
            var monto = importes.GetValueOrDefault((c.Id, c.Tipo));
            var total = denominadores.GetValueOrDefault(c.Tipo);
            return new CategoriaFinancieraDto(c.Id, c.Nombre, c.Tipo, c.Estado, monto,
                total == 0 ? 0 : CalculoVenta.Redondear(monto * 100 / total), c.RowVersion);
        }).ToList();
    }

    public async Task<Pagina<CategoriaFinancieraDto>> Handle(ListarCategoriasFinancieras f, CancellationToken ct)
    {
        f.Validar("nombre", "tipo", "estado", "createdAt");
        var q = db.Leer<CategoriaFinanciera>(f.Estado == EstadoRegistro.Archivado);
        if (f.Estado.HasValue) q = q.Where(x => x.Estado == f.Estado);
        if (f.Tipo.HasValue) q = q.Where(x => x.Tipo == f.Tipo);
        if (f.Texto.Length > 0) q = q.Where(x => x.Nombre.Contains(f.Texto));
        var orden = f.SortBy switch
        {
            "tipo" => f.Orden(q, c => c.Tipo),
            "estado" => f.Orden(q, c => c.Estado),
            "createdAt" => f.Orden(q, c => c.CreatedAt, true),
            _ => f.Orden(q, c => c.Nombre)
        };
        return f.Resultado(await Proyectar(f.Corte(orden), ct), await db.Contar(q, ct));
    }

    public async Task<CategoriaFinancieraDto> Handle(VerCategoriaFinanciera r, CancellationToken ct) =>
        (await Proyectar(db.Leer<CategoriaFinanciera>().Where(x => x.Id == r.Id), ct)).SingleOrDefault() ?? throw ErrorApi.NoExiste();

    public async Task<CategoriaFinancieraDto> Handle(GuardarCategoriaFinanciera r, CancellationToken ct)
    {
        var d = r.Datos;
        Exigir(!string.IsNullOrWhiteSpace(d.Nombre) && d.Nombre.Length <= 240, "nombre", "Indica un nombre de hasta 240 caracteres.");
        Exigir(d.Estado != EstadoRegistro.Archivado, "estado", "Usa la operación de archivado.");
        var tipo = d.Tipo ?? throw ErrorApi.CampoInvalido("tipo", "Selecciona Ingreso o Egreso.");
        var nombre = d.Nombre.Trim();
        var categoria = r.Id.HasValue
            ? await db.Exigir(db.Consultar<CategoriaFinanciera>().Where(c => c.Id == r.Id), ct)
            : new CategoriaFinanciera { Nombre = nombre };
        if (r.Id.HasValue)
        {
            categoria.VerificarVersion(d.RowVersion);
            if (categoria.Tipo != tipo && await db.Contar(db.Leer<MovimientoFinanciero>(true)
                .Where(m => m.CategoriaFinancieraId == categoria.Id), ct) > 0)
                throw new ErrorApi(409, "Una categoría con movimientos debe conservar su tipo.");
            if (d.Estado == EstadoRegistro.Inactivo) await LibroCaja.ValidarBaja(db, categoria, ct);
        }
        else db.Agregar(categoria);
        if (await db.Contar(db.Leer<CategoriaFinanciera>(true)
            .Where(c => c.Id != categoria.Id && c.Tipo == tipo && c.Nombre.ToUpper() == nombre.ToUpper()), ct) > 0)
            throw new ErrorApi(409, "Ya existe una categoría con ese nombre y tipo, incluso entre las archivadas.");
        categoria.Nombre = nombre;
        categoria.Tipo = tipo;
        categoria.Estado = d.Estado;
        await db.Guardar(ct);
        return await Handle(new VerCategoriaFinanciera(categoria.Id), ct);
    }
}
