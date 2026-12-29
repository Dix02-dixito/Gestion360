using FluentValidation;
using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Personal;

public sealed record Reduccion(Guid GastoHormigaId, decimal Porcentaje);
public sealed record SimularAhorro(decimal Meta, int HorizonteMeses, decimal? ReduccionGeneral = null,
    List<Reduccion>? Reducciones = null, int? Anio = null, int? Mes = null) : IRequest<SimulacionAhorroDto>;
public sealed record AhorroPorGastoDto(Guid GastoHormigaId, string Descripcion, decimal CostoMensual,
    decimal Porcentaje, decimal AhorroMensual, decimal AhorroAnual);
public sealed record ProyeccionAhorroDto(int Mes, decimal Acumulado, decimal AcumuladoConAhorroActual);
public sealed record SimulacionAhorroDto(decimal Meta, int HorizonteMeses, decimal AhorroActual, decimal AhorroMensual,
    decimal AhorroAnual, decimal AhorroMensualCombinado, decimal? MesesParaMeta, decimal? MesesConAhorroActual,
    List<AhorroPorGastoDto> PorGasto, List<ProyeccionAhorroDto> Serie);
public sealed record CrearMeta(string Nombre, decimal Monto, int HorizonteMeses, decimal? AhorroMensualObjetivo = null)
    : IRequest<MetaAhorroDto>, ITransaccional;
public sealed record ListarMetas : FiltrosFecha, IRequest<Pagina<MetaAhorroDto>>
{
    public EstadoRegistro? Estado { get; init; }
}
public sealed record MetaAhorroDto(Guid Id, string Nombre, decimal Monto, int HorizonteMeses, decimal AhorroMensualObjetivo,
    DateTime Fecha, EstadoRegistro Estado, byte[] RowVersion);

public sealed class ValidadorSimulador : AbstractValidator<SimularAhorro>
{
    public ValidadorSimulador()
    {
        RuleFor(x => x.Meta).GreaterThan(0).PrecisionScale(18, 2, true);
        RuleFor(x => x.HorizonteMeses).InclusiveBetween(1, 1200);
        RuleFor(x => x.ReduccionGeneral).InclusiveBetween(0, 100);
    }
}

public sealed class Ahorro(IDatos db, TimeProvider reloj) : IRequestHandler<SimularAhorro, SimulacionAhorroDto>,
    IRequestHandler<CrearMeta, MetaAhorroDto>, IRequestHandler<ListarMetas, Pagina<MetaAhorroDto>>
{
    internal static MetaAhorroDto Ver(MetaAhorro x) => new(x.Id, x.Nombre, x.Monto, x.HorizonteMeses, x.AhorroMensualObjetivo,
        x.Fecha, x.Estado, x.RowVersion);

    public async Task<SimulacionAhorroDto> Handle(SimularAhorro r, CancellationToken ct)
    {
        var mes = MesPersonal.Obtener(r.Anio, r.Mes, reloj.GetUtcNow().UtcDateTime);
        var gastos = await db.Listar(Hormiga.Activos(db, mes).OrderBy(x => x.Descripcion).ThenBy(x => x.Id), ct);
        var validos = gastos.Select(g => g.Id).ToHashSet();
        var porcentajes = new Dictionary<Guid, decimal>();
        var reducciones = r.Reducciones ?? [];
        for (int i = 0; i < reducciones.Count; i++)
        {
            var opcion = reducciones[i] ?? throw ErrorApi.CampoInvalido($"reducciones[{i}]", "Indica una reducción.");
            Exigir(validos.Contains(opcion.GastoHormigaId) && porcentajes.TryAdd(opcion.GastoHormigaId, opcion.Porcentaje),
                $"reducciones[{i}].gastoHormigaId", "Elige un gasto activo del mes sin repetirlo.");
            Exigir(opcion.Porcentaje is >= 0 and <= 100, $"reducciones[{i}].porcentaje", "Usa un porcentaje de 0 a 100.");
        }
        var detalles = gastos.Select(g =>
        {
            var porcentaje = porcentajes.GetValueOrDefault(g.Id, r.ReduccionGeneral ?? 0m);
            var ahorro = PlanAhorro.Reducir(g.CostoUnitario, g.VecesAlMes, porcentaje);
            return new AhorroPorGastoDto(g.Id, g.Descripcion, g.CostoUnitario * g.VecesAlMes, porcentaje, ahorro, ahorro * 12);
        }).ToList();
        var actual = await db.Sumar(db.Asientos(mes.Rango).Select(m => m.Tipo == TipoMovimiento.Ingreso ? m.Monto : -m.Monto), ct);
        var mensual = detalles.Sum(x => x.AhorroMensual);
        var combinado = actual + mensual;
        var serie = Enumerable.Range(1, r.HorizonteMeses).Select(i => new ProyeccionAhorroDto(i, mensual * i, combinado * i)).ToList();
        return new(r.Meta, r.HorizonteMeses, actual, mensual, mensual * 12, combinado,
            PlanAhorro.Meses(r.Meta, mensual), PlanAhorro.Meses(r.Meta, combinado), detalles, serie);
    }

    public async Task<MetaAhorroDto> Handle(CrearMeta r, CancellationToken ct)
    {
        ReglasPersonales.Texto(r.Nombre, "nombre");
        Importe(r.Monto, "monto");
        Exigir(r.HorizonteMeses is >= 1 and <= 1200, "horizonteMeses", "Usa un horizonte de 1 a 1200 meses.");
        var objetivo = r.AhorroMensualObjetivo ?? decimal.Ceiling(r.Monto * 100 / r.HorizonteMeses) / 100;
        Importe(objetivo, "ahorroMensualObjetivo");
        var meta = new MetaAhorro
        {
            Nombre = r.Nombre.Trim(),
            Monto = r.Monto,
            HorizonteMeses = r.HorizonteMeses,
            AhorroMensualObjetivo = objetivo,
            Fecha = reloj.GetUtcNow().UtcDateTime
        };
        db.Agregar(meta);
        await db.Guardar(ct);
        return Ver(meta);
    }

    public async Task<Pagina<MetaAhorroDto>> Handle(ListarMetas f, CancellationToken ct)
    {
        f.Validar("fecha", "nombre", "monto", "horizonteMeses");
        var rango = f.Fechas(reloj.GetUtcNow().UtcDateTime);
        var q = db.Leer<MetaAhorro>(f.Estado == EstadoRegistro.Archivado).Where(x => x.Fecha >= rango.Inicio && x.Fecha < rango.Fin);
        if (f.Estado.HasValue) q = q.Where(x => x.Estado == f.Estado);
        if (f.Texto.Length > 0) q = q.Where(x => x.Nombre.Contains(f.Texto));
        var orden = f.SortBy switch
        {
            "nombre" => f.Orden(q, x => x.Nombre),
            "monto" => f.Orden(q, x => (double)x.Monto),
            "horizonteMeses" => f.Orden(q, x => x.HorizonteMeses),
            _ => f.Orden(q, x => x.Fecha, true)
        };
        return f.Resultado((await db.Listar(f.Corte(orden), ct)).Select(Ver).ToList(), await db.Contar(q, ct));
    }
}
