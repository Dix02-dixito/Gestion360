using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Personal;

public sealed record ListarHormiga : FiltrosPagina, IRequest<Pagina<GastoHormigaDto>>
{
    public int? Anio { get; init; }
    public int? Mes { get; init; }
    public Guid? CategoriaId { get; init; }
    public EstadoRegistro? Estado { get; init; }
}
public sealed record DatosHormiga(string Descripcion, decimal CostoUnitario, int VecesAlMes, int? Anio = null,
    int? Mes = null, Guid? CategoriaId = null, EstadoRegistro Estado = EstadoRegistro.Activo, byte[]? RowVersion = null);
public sealed record GastoHormigaDto(Guid Id, string Descripcion, decimal CostoUnitario, int VecesAlMes, decimal TotalMensual,
    decimal TotalAnual, int Anio, int Mes, Guid? CategoriaId, EstadoRegistro Estado, byte[] RowVersion);
public sealed record AnalisisHormigaDto(int Anio, int Mes, decimal TotalMensual, decimal TotalAnual,
    decimal Gastos, decimal? PorcentajeSobreGastos, GastoHormigaDto? MayorPeso, decimal MesAnterior,
    decimal Variacion, decimal? VariacionPorcentaje);
public sealed record VerHormiga(Guid Id) : IRequest<GastoHormigaDto>;
public sealed record GuardarHormiga(Guid? Id, DatosHormiga Datos) : IRequest<GastoHormigaDto>, ITransaccional;
public sealed record AnalisisHormiga(int? Anio, int? Mes) : IRequest<AnalisisHormigaDto>;

public sealed class Hormiga(IDatos db, TimeProvider reloj) : IRequestHandler<ListarHormiga, Pagina<GastoHormigaDto>>,
    IRequestHandler<VerHormiga, GastoHormigaDto>, IRequestHandler<GuardarHormiga, GastoHormigaDto>,
    IRequestHandler<AnalisisHormiga, AnalisisHormigaDto>
{
    private static GastoHormigaDto Ver(GastoHormiga h) => new(h.Id, h.Descripcion, h.CostoUnitario,
        h.VecesAlMes, h.CostoUnitario * h.VecesAlMes, h.CostoUnitario * h.VecesAlMes * 12,
        h.Anio, h.Mes, h.CategoriaPersonalId, h.Estado, h.RowVersion);

    internal static IQueryable<GastoHormiga> Activos(IDatos db, MesPersonal mes) =>
        db.Leer<GastoHormiga>().Where(h => h.Estado == EstadoRegistro.Activo && h.Anio == mes.Anio && h.Mes == mes.Mes);

    public async Task<Pagina<GastoHormigaDto>> Handle(ListarHormiga f, CancellationToken ct)
    {
        f.Validar("descripcion", "costoUnitario", "vecesAlMes", "totalMensual");
        var mes = MesPersonal.Obtener(f.Anio, f.Mes, reloj.GetUtcNow().UtcDateTime);
        var q = db.Leer<GastoHormiga>(f.Estado == EstadoRegistro.Archivado).Where(h => h.Anio == mes.Anio && h.Mes == mes.Mes);
        if (f.Estado.HasValue) q = q.Where(h => h.Estado == f.Estado);
        if (f.CategoriaId.HasValue) q = q.Where(h => h.CategoriaPersonalId == f.CategoriaId);
        if (f.Texto.Length > 0) q = q.Where(h => h.Descripcion.Contains(f.Texto));
        var orden = f.SortBy switch
        {
            "descripcion" => f.Orden(q, h => h.Descripcion),
            "costoUnitario" => f.Orden(q, h => (double)h.CostoUnitario),
            "vecesAlMes" => f.Orden(q, h => h.VecesAlMes),
            _ => f.Orden(q, h => (double)(h.CostoUnitario * h.VecesAlMes), true)
        };
        return f.Resultado((await db.Listar(f.Corte(orden), ct)).Select(Ver).ToList(), await db.Contar(q, ct));
    }

    public async Task<GastoHormigaDto> Handle(VerHormiga r, CancellationToken ct) =>
        Ver(await db.Exigir(db.Leer<GastoHormiga>().Where(x => x.Id == r.Id), ct));

    public async Task<GastoHormigaDto> Handle(GuardarHormiga r, CancellationToken ct)
    {
        var d = r.Datos;
        ReglasPersonales.Texto(d.Descripcion, "descripcion");
        ReglasPersonales.Estado(d.Estado);
        Importe(d.CostoUnitario, "costoUnitario");
        Exigir(d.VecesAlMes > 0, "vecesAlMes", "Indica una frecuencia positiva.");
        Importe(d.VecesAlMes * d.CostoUnitario, "vecesAlMes");
        var h = r.Id.HasValue ? await db.Exigir(db.Consultar<GastoHormiga>().Where(x => x.Id == r.Id), ct)
            : new GastoHormiga { Descripcion = d.Descripcion };
        if (r.Id.HasValue) h.VerificarVersion(d.RowVersion);
        else db.Agregar(h);
        var mes = MesPersonal.Obtener(d.Anio ?? (r.Id.HasValue ? h.Anio : null), d.Mes ?? (r.Id.HasValue ? h.Mes : null),
            reloj.GetUtcNow().UtcDateTime);
        await db.ValidarCategoria(d.CategoriaId, TipoCategoriaPersonal.Gasto, ct);
        h.Descripcion = d.Descripcion.Trim();
        h.CostoUnitario = d.CostoUnitario;
        h.VecesAlMes = d.VecesAlMes;
        h.Anio = mes.Anio;
        h.Mes = mes.Mes;
        h.CategoriaPersonalId = d.CategoriaId;
        h.Estado = d.Estado;
        await db.Guardar(ct);
        return Ver(h);
    }

    public async Task<AnalisisHormigaDto> Handle(AnalisisHormiga r, CancellationToken ct)
    {
        var mes = MesPersonal.Obtener(r.Anio, r.Mes, reloj.GetUtcNow().UtcDateTime);
        var filas = (await db.Listar(Activos(db, mes), ct)).Select(Ver).ToList();
        var actual = filas.Sum(h => h.TotalMensual);
        var anterior = await db.Sumar(Activos(db, mes.Mover(-1)).Select(x => x.CostoUnitario * x.VecesAlMes), ct);
        var gastos = await db.Sumar(db.Asientos(mes.Rango).Where(m => m.Tipo == TipoMovimiento.Egreso).Select(m => m.Monto), ct);
        return new(mes.Anio, mes.Mes, actual, actual * 12, gastos, gastos == 0 ? null : CalculoVenta.Redondear(actual * 100 / gastos),
            filas.OrderByDescending(h => h.TotalMensual).ThenBy(h => h.Id).FirstOrDefault(), anterior, actual - anterior,
            anterior == 0 ? null : CalculoVenta.Redondear((actual - anterior) * 100 / anterior));
    }
}
