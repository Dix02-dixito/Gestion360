using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Personal;

public sealed record FiltrosPersonales : FiltrosFecha
{
    public Guid? CuentaId { get; init; }
    public Guid? CategoriaId { get; init; }
    public TipoPersonal? Tipo { get; init; }
    public Frecuencia? Frecuencia { get; init; }
    public EstadoRegistro? Estado { get; init; }
}

public sealed record DatosIngreso(string Nombre, TipoPersonal? Tipo, decimal Monto, Guid CuentaId, Frecuencia Frecuencia = Frecuencia.Unica,
    int? DiaCobro = null, Guid? CategoriaId = null, DateTimeOffset? Fecha = null, EstadoRegistro Estado = EstadoRegistro.Activo, byte[]? RowVersion = null);
public sealed record DatosGasto(string Descripcion, Guid CategoriaId, TipoPersonal? Tipo, decimal Monto, Guid CuentaId,
    int? DiaPago = null, Frecuencia? Frecuencia = null, DateTimeOffset? Fecha = null, EstadoRegistro Estado = EstadoRegistro.Activo, byte[]? RowVersion = null);
public sealed record IngresoPersonalDto(Guid Id, string Nombre, TipoPersonal Tipo, decimal Monto, Guid CuentaId,
    Guid? CategoriaId, Frecuencia Frecuencia, int? DiaCobro, DateTime Fecha, DateTime? ProximaEjecucion, Guid? OrigenId,
    EstadoRegistro Estado, byte[] RowVersion);
public sealed record GastoPersonalDto(Guid Id, string Descripcion, TipoPersonal Tipo, decimal Monto, Guid CuentaId,
    Guid CategoriaId, Frecuencia Frecuencia, int? DiaPago, DateTime Fecha, DateTime? ProximaEjecucion, Guid? OrigenId,
    EstadoRegistro Estado, byte[] RowVersion);
public sealed record ListarIngresos(FiltrosPersonales Filtros) : IRequest<Pagina<IngresoPersonalDto>>;
public sealed record VerIngreso(Guid Id) : IRequest<IngresoPersonalDto>;
public sealed record GuardarIngreso(Guid? Id, DatosIngreso Datos) : IRequest<IngresoPersonalDto>, ITransaccional;
public sealed record ListarGastos(FiltrosPersonales Filtros) : IRequest<Pagina<GastoPersonalDto>>;
public sealed record VerGasto(Guid Id) : IRequest<GastoPersonalDto>;
public sealed record GuardarGasto(Guid? Id, DatosGasto Datos) : IRequest<GastoPersonalDto>, ITransaccional;

public sealed class IngresosGastos(IDatos db, TimeProvider reloj) : IRequestHandler<ListarIngresos, Pagina<IngresoPersonalDto>>,
    IRequestHandler<ListarGastos, Pagina<GastoPersonalDto>>, IRequestHandler<VerIngreso, IngresoPersonalDto>,
    IRequestHandler<VerGasto, GastoPersonalDto>, IRequestHandler<GuardarIngreso, IngresoPersonalDto>, IRequestHandler<GuardarGasto, GastoPersonalDto>
{
    private static IngresoPersonalDto Ver(IngresoPersonal i) => new(i.Id, i.Nombre, i.Tipo, i.Monto, i.CuentaId,
        i.CategoriaPersonalId, i.Frecuencia, i.DiaCobro, i.Fecha, i.ProximaEjecucion, i.OrigenId, i.Estado, i.RowVersion);
    private static GastoPersonalDto Ver(GastoPersonal g) => new(g.Id, g.Descripcion, g.Tipo, g.Monto, g.CuentaId,
        g.CategoriaPersonalId, g.Frecuencia, g.DiaPago, g.Fecha, g.ProximaEjecucion, g.OrigenId, g.Estado, g.RowVersion);

    public async Task<Pagina<IngresoPersonalDto>> Handle(ListarIngresos r, CancellationToken ct)
    {
        var f = r.Filtros;
        f.Validar("fecha", "nombre", "tipo", "monto", "diaCobro");
        var rango = f.Fechas(reloj.GetUtcNow().UtcDateTime);
        var q = db.Leer<IngresoPersonal>(f.Estado == EstadoRegistro.Archivado).Where(i => i.Fecha >= rango.Inicio && i.Fecha < rango.Fin);
        if (f.Estado.HasValue) q = q.Where(i => i.Estado == f.Estado);
        if (f.CuentaId.HasValue) q = q.Where(i => i.CuentaId == f.CuentaId);
        if (f.CategoriaId.HasValue) q = q.Where(i => i.CategoriaPersonalId == f.CategoriaId);
        if (f.Tipo.HasValue) q = q.Where(i => i.Tipo == f.Tipo);
        if (f.Frecuencia.HasValue) q = q.Where(i => i.Frecuencia == f.Frecuencia);
        if (f.Texto.Length > 0) q = q.Where(i => i.Nombre.Contains(f.Texto));
        var orden = f.SortBy switch
        {
            "nombre" => f.Orden(q, i => i.Nombre),
            "tipo" => f.Orden(q, i => i.Tipo),
            "monto" => f.Orden(q, i => (double)i.Monto),
            "diaCobro" => f.Orden(q, i => i.DiaCobro),
            _ => f.Orden(q, i => i.Fecha, true)
        };
        return f.Resultado((await db.Listar(f.Corte(orden), ct)).Select(Ver).ToList(), await db.Contar(q, ct));
    }

    public async Task<Pagina<GastoPersonalDto>> Handle(ListarGastos r, CancellationToken ct)
    {
        var f = r.Filtros;
        f.Validar("fecha", "descripcion", "tipo", "monto", "diaPago");
        var rango = f.Fechas(reloj.GetUtcNow().UtcDateTime);
        var q = db.Leer<GastoPersonal>(f.Estado == EstadoRegistro.Archivado).Where(g => g.Fecha >= rango.Inicio && g.Fecha < rango.Fin);
        if (f.Estado.HasValue) q = q.Where(g => g.Estado == f.Estado);
        if (f.CuentaId.HasValue) q = q.Where(g => g.CuentaId == f.CuentaId);
        if (f.CategoriaId.HasValue) q = q.Where(g => g.CategoriaPersonalId == f.CategoriaId);
        if (f.Tipo.HasValue) q = q.Where(g => g.Tipo == f.Tipo);
        if (f.Frecuencia.HasValue) q = q.Where(g => g.Frecuencia == f.Frecuencia);
        if (f.Texto.Length > 0) q = q.Where(g => g.Descripcion.Contains(f.Texto));
        var orden = f.SortBy switch
        {
            "descripcion" => f.Orden(q, g => g.Descripcion),
            "tipo" => f.Orden(q, g => g.Tipo),
            "monto" => f.Orden(q, g => (double)g.Monto),
            "diaPago" => f.Orden(q, g => g.DiaPago),
            _ => f.Orden(q, g => g.Fecha, true)
        };
        return f.Resultado((await db.Listar(f.Corte(orden), ct)).Select(Ver).ToList(), await db.Contar(q, ct));
    }

    public async Task<IngresoPersonalDto> Handle(VerIngreso r, CancellationToken ct) =>
        Ver(await db.Exigir(db.Leer<IngresoPersonal>().Where(x => x.Id == r.Id), ct));

    public async Task<GastoPersonalDto> Handle(VerGasto r, CancellationToken ct) =>
        Ver(await db.Exigir(db.Leer<GastoPersonal>().Where(x => x.Id == r.Id), ct));

    private async Task<DateTime?> Programar(Guid id, bool ingreso, Guid? origen, DateTime fecha, DateTime anterior,
        int? dia, Frecuencia frecuencia, DateTime ahora, CancellationToken ct)
    {
        if (origen.HasValue)
        {
            Exigir(fecha == anterior && frecuencia == Frecuencia.Unica, "fecha", "La fecha de una ejecución ya generada es fija.");
            return null;
        }
        var ultima = ingreso
            ? await db.Primero(db.Leer<IngresoPersonal>(true).Where(i => i.OrigenId == id).OrderByDescending(i => i.Fecha).Select(i => (DateTime?)i.Fecha), ct)
            : await db.Primero(db.Leer<GastoPersonal>(true).Where(g => g.OrigenId == id).OrderByDescending(g => g.Fecha).Select(g => (DateTime?)g.Fecha), ct);
        if (ultima.HasValue)
        {
            Exigir(fecha == anterior, "fecha", "Conserva la fecha original de la serie.");
            return ReglasPersonales.Proxima(ultima.Value, dia ?? Intervalo.Local(fecha).Day, frecuencia);
        }
        return LibroPersonal.Programar(fecha, frecuencia, dia, ahora, origen);
    }

    public async Task<IngresoPersonalDto> Handle(GuardarIngreso r, CancellationToken ct)
    {
        var d = r.Datos;
        ReglasPersonales.Texto(d.Nombre, "nombre");
        ReglasPersonales.Estado(d.Estado);
        Importe(d.Monto, "monto");
        Exigir(d.DiaCobro is null or >= 1 and <= 31, "diaCobro", "Indica un día de cobro entre 1 y 31.");
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var i = r.Id.HasValue ? await db.Exigir(db.Consultar<IngresoPersonal>().Where(x => x.Id == r.Id), ct)
            : new IngresoPersonal { Nombre = d.Nombre };
        if (r.Id.HasValue) i.VerificarVersion(d.RowVersion);
        else db.Agregar(i);
        var fecha = LibroPersonal.FechaInicial(d.Fecha, d.DiaCobro, r.Id.HasValue ? i.Fecha : null, ahora);
        if (!r.Id.HasValue || i.Fecha != fecha || i.DiaCobro != d.DiaCobro || i.Frecuencia != d.Frecuencia || i.ProximaEjecucion == fecha && fecha <= ahora)
            i.ProximaEjecucion = await Programar(i.Id, true, i.OrigenId, fecha, i.Fecha, d.DiaCobro, d.Frecuencia, ahora, ct);
        i.Nombre = d.Nombre.Trim();
        i.Tipo = d.Tipo ?? throw ErrorApi.CampoInvalido("tipo", "Indica Fijo o Variable.");
        i.Monto = d.Monto;
        i.CuentaId = d.CuentaId;
        i.CategoriaPersonalId = d.CategoriaId;
        i.Frecuencia = d.Frecuencia;
        i.DiaCobro = d.DiaCobro;
        i.Fecha = fecha;
        i.Estado = d.Estado;
        await LibroPersonal.Sincronizar(db, i, ahora, ct);
        await db.Guardar(ct);
        return Ver(i);
    }

    public async Task<GastoPersonalDto> Handle(GuardarGasto r, CancellationToken ct)
    {
        var d = r.Datos;
        ReglasPersonales.Texto(d.Descripcion, "descripcion");
        ReglasPersonales.Estado(d.Estado);
        Importe(d.Monto, "monto");
        Exigir(d.DiaPago is null or >= 1 and <= 31, "diaPago", "Indica un día de pago entre 1 y 31.");
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var g = r.Id.HasValue ? await db.Exigir(db.Consultar<GastoPersonal>().Where(x => x.Id == r.Id), ct)
            : new GastoPersonal { Descripcion = d.Descripcion };
        if (r.Id.HasValue) g.VerificarVersion(d.RowVersion);
        else db.Agregar(g);
        var frecuencia = d.Frecuencia ?? (r.Id.HasValue ? g.Frecuencia :
            d.Tipo == TipoPersonal.Fijo && d.DiaPago.HasValue ? Frecuencia.Mensual : Frecuencia.Unica);
        var fecha = LibroPersonal.FechaInicial(d.Fecha, d.DiaPago, r.Id.HasValue ? g.Fecha : null, ahora);
        if (!r.Id.HasValue || g.Fecha != fecha || g.DiaPago != d.DiaPago || g.Frecuencia != frecuencia || g.ProximaEjecucion == fecha && fecha <= ahora)
            g.ProximaEjecucion = await Programar(g.Id, false, g.OrigenId, fecha, g.Fecha, d.DiaPago, frecuencia, ahora, ct);
        g.Descripcion = d.Descripcion.Trim();
        g.Tipo = d.Tipo ?? throw ErrorApi.CampoInvalido("tipo", "Indica Fijo o Variable.");
        g.Monto = d.Monto;
        g.CuentaId = d.CuentaId;
        g.CategoriaPersonalId = d.CategoriaId;
        g.Frecuencia = frecuencia;
        g.DiaPago = d.DiaPago;
        g.Fecha = fecha;
        g.Estado = d.Estado;
        await LibroPersonal.Sincronizar(db, g, ahora, ct);
        await db.Guardar(ct);
        return Ver(g);
    }
}
