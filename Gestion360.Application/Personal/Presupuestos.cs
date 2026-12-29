using Gestion360.Application.Exportaciones;
using Gestion360.Application.Comercio;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Personal;

public sealed record ListarPresupuestos : FiltrosPagina, IRequest<PresupuestosDto>
{
    public int? Anio { get; init; }
    public int? Mes { get; init; }
    public AlertaPresupuesto? Alerta { get; init; }
    public Guid? CategoriaId { get; init; }
}
public sealed record DatosPresupuesto(int Anio, int Mes, decimal? Monto, byte[]? RowVersion = null);
public sealed record GuardarPresupuesto(Guid CategoriaId, DatosPresupuesto Datos) : IRequest<PresupuestoDto>, ITransaccional;
public sealed record CopiarPresupuestos(int Anio, int Mes, bool Sobrescribir = false) : IRequest<CopiaPresupuestosDto>, ITransaccional;
public sealed record CopiaPresupuestosDto(int Anio, int Mes, int Copiados, int Omitidos);
public sealed record PresupuestoDto(Guid CategoriaId, string Categoria, string? Icono, int Anio, int Mes,
    decimal? Presupuesto, decimal Gastado, decimal Disponible, decimal? Porcentaje, AlertaPresupuesto Alerta,
    decimal DisponiblePorDia, byte[]? RowVersion);
public sealed record PresupuestosDto(List<PresupuestoDto> Items, int Page, int PageSize, int TotalItems, int TotalPages,
    int Anio, int Mes, decimal Presupuesto, decimal Gastado, decimal SinPresupuestar, decimal Disponible,
    decimal DisponiblePorDia, int DiasRestantes) : IPaginaInforme<PresupuestoDto>;

public sealed class Presupuestos(IDatos db, TimeProvider reloj) : IRequestHandler<ListarPresupuestos, PresupuestosDto>,
    IRequestHandler<GuardarPresupuesto, PresupuestoDto>, IRequestHandler<CopiarPresupuestos, CopiaPresupuestosDto>
{
    internal static async Task<List<PresupuestoDto>> Calcular(IDatos db, MesPersonal mes, DateTime ahora, CancellationToken ct)
    {
        var limites = (await db.Listar(db.Leer<Presupuesto>().Where(x => x.Anio == mes.Anio && x.Mes == mes.Mes), ct))
            .ToDictionary(p => p.CategoriaPersonalId);
        var gastos = (await db.Listar(db.Asientos(mes.Rango).Where(m => m.Tipo == TipoMovimiento.Egreso &&
            m.CategoriaPersonalId != null).GroupBy(m => m.CategoriaPersonalId!.Value)
            .Select(g => new { Id = g.Key, Monto = g.Sum(m => m.Monto) }), ct)).ToDictionary(g => g.Id, g => g.Monto);
        var dias = mes.DiasRestantes(ahora);
        var categorias = await db.Listar(db.Leer<CategoriaPersonal>(true).Where(c => c.Tipo == TipoCategoriaPersonal.Gasto), ct);
        return categorias.Where(c => c.Estado == EstadoRegistro.Activo || limites.ContainsKey(c.Id) || gastos.ContainsKey(c.Id))
            .Select(c =>
            {
                var p = limites.GetValueOrDefault(c.Id);
                var gasto = gastos.GetValueOrDefault(c.Id);
                var avance = AvancePresupuesto.Calcular(p?.Monto, gasto, dias);
                return new PresupuestoDto(c.Id, c.Nombre, c.Icono, mes.Anio, mes.Mes, p?.Monto, gasto, avance.Disponible,
                    avance.Porcentaje, avance.Alerta, avance.DisponiblePorDia, p?.RowVersion);
            }).ToList();
    }

    public async Task<PresupuestosDto> Handle(ListarPresupuestos f, CancellationToken ct)
    {
        f.Validar("categoria", "presupuesto", "gastado", "disponible", "porcentaje", "alerta");
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var mes = MesPersonal.Obtener(f.Anio, f.Mes, ahora);
        var filas = (await Calcular(db, mes, ahora, ct)).Where(x =>
            (!f.Alerta.HasValue || x.Alerta == f.Alerta) && (!f.CategoriaId.HasValue || x.CategoriaId == f.CategoriaId) &&
            x.Categoria.Contains(f.Texto, StringComparison.OrdinalIgnoreCase)).ToList();
        var q = filas.AsQueryable();
        var orden = f.SortBy switch
        {
            "presupuesto" => f.Orden(q, x => x.Presupuesto, true),
            "gastado" => f.Orden(q, x => x.Gastado, true),
            "disponible" => f.Orden(q, x => x.Disponible),
            "porcentaje" => f.Orden(q, x => x.Porcentaje, true),
            "alerta" => f.Orden(q, x => x.Alerta, true),
            _ => f.Orden(q, x => x.Categoria)
        };
        var pagina = f.Paginar(orden.ThenBy(x => x.CategoriaId), filas.Count);
        var limite = filas.Sum(x => x.Presupuesto ?? 0);
        var gastado = filas.Sum(x => x.Gastado);
        var dias = mes.DiasRestantes(ahora);
        var avance = AvancePresupuesto.Calcular(limite, gastado, dias);
        return new(pagina.Items, pagina.Page, pagina.PageSize, pagina.TotalItems, pagina.TotalPages, mes.Anio, mes.Mes,
            limite, gastado, filas.Where(x => x.Presupuesto == null).Sum(x => x.Gastado), avance.Disponible, avance.DisponiblePorDia, dias);
    }

    public async Task<PresupuestoDto> Handle(GuardarPresupuesto r, CancellationToken ct)
    {
        var d = r.Datos;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var mes = MesPersonal.Obtener(d.Anio, d.Mes, ahora);
        var monto = d.Monto ?? throw ErrorApi.CampoInvalido("monto", "Indica el presupuesto del mes.");
        Importe(monto, "monto", true);
        await db.ValidarCategoria(r.CategoriaId, TipoCategoriaPersonal.Gasto, ct);
        var p = await db.Primero(db.Consultar<Presupuesto>().Where(p => p.CategoriaPersonalId == r.CategoriaId &&
            p.Anio == mes.Anio && p.Mes == mes.Mes), ct);
        if (p == null)
        {
            if (d.RowVersion != null) throw ErrorApi.Conflicto();
            p = new Presupuesto { CategoriaPersonalId = r.CategoriaId, Anio = mes.Anio, Mes = mes.Mes };
            db.Agregar(p);
        }
        else p.VerificarVersion(d.RowVersion);
        p.Monto = monto;
        await db.Guardar(ct);
        return (await Calcular(db, mes, ahora, ct)).Single(x => x.CategoriaId == r.CategoriaId);
    }

    public async Task<CopiaPresupuestosDto> Handle(CopiarPresupuestos r, CancellationToken ct)
    {
        var mes = MesPersonal.Obtener(r.Anio, r.Mes, reloj.GetUtcNow().UtcDateTime);
        var destino = mes.Mover(1);
        Exigir(destino.Anio <= 9998, "anio", "El mes de destino está fuera del intervalo válido.");
        var origen = await db.Listar(db.Leer<Presupuesto>().Where(x => x.Anio == r.Anio && x.Mes == r.Mes), ct);
        var activos = (await db.Listar(db.Leer<CategoriaPersonal>().Where(c => c.Estado == EstadoRegistro.Activo &&
            c.Tipo == TipoCategoriaPersonal.Gasto).Select(c => c.Id), ct)).ToHashSet();
        var anteriores = (await db.Listar(db.Consultar<Presupuesto>().Where(x => x.Anio == destino.Anio && x.Mes == destino.Mes), ct))
            .ToDictionary(x => x.CategoriaPersonalId);
        int copiados = 0;
        foreach (var p in origen.Where(x => activos.Contains(x.CategoriaPersonalId)))
        {
            if (!anteriores.TryGetValue(p.CategoriaPersonalId, out var nuevo))
            {
                nuevo = new Presupuesto { Anio = destino.Anio, Mes = destino.Mes, CategoriaPersonalId = p.CategoriaPersonalId };
                db.Agregar(nuevo);
            }
            else if (!r.Sobrescribir) continue;
            nuevo.Monto = p.Monto;
            copiados++;
        }
        await db.Guardar(ct);
        return new(destino.Anio, destino.Mes, copiados, origen.Count - copiados);
    }
}
