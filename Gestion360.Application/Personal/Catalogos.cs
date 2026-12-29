using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Personal;

public sealed record ListarCategoriasPersonales : FiltrosPagina, IRequest<Pagina<CategoriaPersonalDto>>
{
    public EstadoRegistro? Estado { get; init; }
    public TipoCategoriaPersonal? Tipo { get; init; }
}
public sealed record DatosCategoriaPersonal(string Nombre, TipoCategoriaPersonal? Tipo, string? Icono = null,
    EstadoRegistro Estado = EstadoRegistro.Activo, byte[]? RowVersion = null);
public sealed record CategoriaPersonalDto(Guid Id, string Nombre, TipoCategoriaPersonal Tipo, string? Icono,
    EstadoRegistro Estado, byte[] RowVersion);
public sealed record VerCategoriaPersonal(Guid Id) : IRequest<CategoriaPersonalDto>;
public sealed record GuardarCategoriaPersonal(Guid? Id, DatosCategoriaPersonal Datos) : IRequest<CategoriaPersonalDto>, ITransaccional;

public sealed class CategoriasPersonales(IDatos db) : IRequestHandler<ListarCategoriasPersonales, Pagina<CategoriaPersonalDto>>,
    IRequestHandler<VerCategoriaPersonal, CategoriaPersonalDto>, IRequestHandler<GuardarCategoriaPersonal, CategoriaPersonalDto>
{
    private static CategoriaPersonalDto Ver(CategoriaPersonal c) => new(c.Id, c.Nombre, c.Tipo, c.Icono, c.Estado, c.RowVersion);

    public async Task<Pagina<CategoriaPersonalDto>> Handle(ListarCategoriasPersonales f, CancellationToken ct)
    {
        f.Validar("nombre", "tipo", "estado", "createdAt");
        var q = db.Leer<CategoriaPersonal>(f.Estado == EstadoRegistro.Archivado);
        if (f.Estado.HasValue) q = q.Where(c => c.Estado == f.Estado);
        if (f.Tipo.HasValue) q = q.Where(c => c.Tipo == f.Tipo);
        if (f.Texto.Length > 0) q = q.Where(c => c.Nombre.Contains(f.Texto));
        var orden = f.SortBy switch
        {
            "estado" => f.Orden(q, c => c.Estado),
            "tipo" => f.Orden(q, c => c.Tipo),
            "createdAt" => f.Orden(q, c => c.CreatedAt, true),
            _ => f.Orden(q, c => c.Nombre)
        };
        return f.Resultado((await db.Listar(f.Corte(orden), ct)).Select(Ver).ToList(), await db.Contar(q, ct));
    }

    public async Task<CategoriaPersonalDto> Handle(VerCategoriaPersonal r, CancellationToken ct) =>
        Ver(await db.Exigir(db.Leer<CategoriaPersonal>().Where(c => c.Id == r.Id), ct));

    internal static async Task ValidarBaja(IDatos db, Guid id, CancellationToken ct)
    {
        if (await db.Contar(db.Leer<GastoPersonal>().Where(g => g.CategoriaPersonalId == id &&
                g.ProximaEjecucion != null && g.Estado == EstadoRegistro.Activo), ct) > 0 ||
            await db.Contar(db.Leer<IngresoPersonal>().Where(i => i.CategoriaPersonalId == id &&
                i.ProximaEjecucion != null && i.Estado == EstadoRegistro.Activo), ct) > 0)
            throw new ErrorApi(409, "Reasigna los ingresos o gastos programados de esta categoría.");
    }

    public async Task<CategoriaPersonalDto> Handle(GuardarCategoriaPersonal r, CancellationToken ct)
    {
        var d = r.Datos;
        ReglasPersonales.Texto(d.Nombre, "nombre");
        ReglasPersonales.Estado(d.Estado);
        Exigir(d.Icono?.Length is not > 240, "icono", "El ícono admite hasta 240 caracteres.");
        var tipo = d.Tipo ?? throw ErrorApi.CampoInvalido("tipo", "Selecciona Gasto o Ingreso.");
        var nombre = d.Nombre.Trim();
        var c = r.Id.HasValue ? await db.Exigir(db.Consultar<CategoriaPersonal>().Where(x => x.Id == r.Id), ct)
            : new CategoriaPersonal { Nombre = nombre };
        if (r.Id.HasValue)
        {
            c.VerificarVersion(d.RowVersion);
            if (d.Estado == EstadoRegistro.Inactivo) await ValidarBaja(db, c.Id, ct);
            if (c.Tipo != tipo && (await db.Contar(db.Leer<GastoPersonal>(true).Where(x => x.CategoriaPersonalId == c.Id), ct) > 0 ||
                await db.Contar(db.Leer<IngresoPersonal>(true).Where(x => x.CategoriaPersonalId == c.Id), ct) > 0 ||
                await db.Contar(db.Leer<Presupuesto>(true).Where(x => x.CategoriaPersonalId == c.Id), ct) > 0 ||
                await db.Contar(db.Leer<GastoHormiga>(true).Where(x => x.CategoriaPersonalId == c.Id), ct) > 0))
                throw new ErrorApi(409, "Una categoría con historial conserva su tipo.");
        }
        else db.Agregar(c);
        if (await db.Contar(db.Leer<CategoriaPersonal>(true).Where(x => x.Id != c.Id && x.Tipo == tipo &&
            x.Nombre.ToUpper() == nombre.ToUpper()), ct) > 0)
            throw new ErrorApi(409, "Ya existe una categoría de ese tipo con el mismo nombre.");
        c.Nombre = nombre;
        c.Icono = d.Icono?.Trim();
        c.Estado = d.Estado;
        c.Tipo = tipo;
        await db.Guardar(ct);
        return Ver(c);
    }
}

public sealed record ListarRecordatorios : FiltrosFecha, IRequest<Pagina<RecordatorioDto>>
{
    public EstadoRegistro? Estado { get; init; }
    public bool? Completado { get; init; }
    public Frecuencia? Frecuencia { get; init; }
}
public sealed record DatosRecordatorio(string Titulo, DateTimeOffset Fecha, string? Detalle = null, decimal? Monto = null,
    Frecuencia Frecuencia = Frecuencia.Unica, bool Completado = false, EstadoRegistro Estado = EstadoRegistro.Activo, byte[]? RowVersion = null);
public sealed record RecordatorioDto(Guid Id, string Titulo, DateTime Fecha, string? Detalle, decimal? Monto,
    Frecuencia Frecuencia, bool Completado, EstadoRegistro Estado, byte[] RowVersion);
public sealed record VerRecordatorio(Guid Id) : IRequest<RecordatorioDto>;
public sealed record GuardarRecordatorio(Guid? Id, DatosRecordatorio Datos) : IRequest<RecordatorioDto>, ITransaccional;

public sealed class Recordatorios(IDatos db, TimeProvider reloj) : IRequestHandler<ListarRecordatorios, Pagina<RecordatorioDto>>,
    IRequestHandler<VerRecordatorio, RecordatorioDto>, IRequestHandler<GuardarRecordatorio, RecordatorioDto>
{
    private static RecordatorioDto Ver(Recordatorio x) => new(x.Id, x.Titulo, x.Fecha, x.Detalle, x.Monto, x.Frecuencia, x.Completado, x.Estado, x.RowVersion);

    public async Task<Pagina<RecordatorioDto>> Handle(ListarRecordatorios f, CancellationToken ct)
    {
        f.Validar("fecha", "titulo", "monto", "completado");
        var rango = f.Fechas(reloj.GetUtcNow().UtcDateTime);
        var q = db.Leer<Recordatorio>(f.Estado == EstadoRegistro.Archivado).Where(x => x.Fecha >= rango.Inicio && x.Fecha < rango.Fin);
        if (f.Estado.HasValue) q = q.Where(x => x.Estado == f.Estado);
        if (f.Completado.HasValue) q = q.Where(x => x.Completado == f.Completado);
        if (f.Frecuencia.HasValue) q = q.Where(x => x.Frecuencia == f.Frecuencia);
        if (f.Texto.Length > 0) q = q.Where(x => x.Titulo.Contains(f.Texto) || x.Detalle != null && x.Detalle.Contains(f.Texto));
        var orden = f.SortBy switch
        {
            "titulo" => f.Orden(q, x => x.Titulo),
            "monto" => f.Orden(q, x => (double?)x.Monto),
            "completado" => f.Orden(q, x => x.Completado),
            _ => f.Orden(q, x => x.Fecha)
        };
        return f.Resultado((await db.Listar(f.Corte(orden), ct)).Select(Ver).ToList(), await db.Contar(q, ct));
    }

    public async Task<RecordatorioDto> Handle(VerRecordatorio r, CancellationToken ct) =>
        Ver(await db.Exigir(db.Leer<Recordatorio>().Where(x => x.Id == r.Id), ct));

    public async Task<RecordatorioDto> Handle(GuardarRecordatorio r, CancellationToken ct)
    {
        var d = r.Datos;
        ReglasPersonales.Texto(d.Titulo, "titulo");
        ReglasPersonales.Estado(d.Estado);
        Exigir(d.Detalle?.Length is not > 240, "detalle", "Usa hasta 240 caracteres.");
        Exigir(d.Fecha.Year is >= 2 and <= 9998, "fecha", "Fecha inválida.");
        if (d.Monto.HasValue) Importe(d.Monto.Value, "monto", true);
        var x = r.Id.HasValue ? await db.Exigir(db.Consultar<Recordatorio>().Where(y => y.Id == r.Id), ct)
            : new Recordatorio { Titulo = d.Titulo };
        if (r.Id.HasValue) x.VerificarVersion(d.RowVersion);
        else db.Agregar(x);
        x.Titulo = d.Titulo.Trim();
        x.Detalle = d.Detalle?.Trim();
        x.Fecha = d.Fecha.UtcDateTime;
        x.Monto = d.Monto;
        x.Frecuencia = d.Frecuencia;
        x.Completado = d.Completado;
        x.Estado = d.Estado;
        await db.Guardar(ct);
        return Ver(x);
    }
}
