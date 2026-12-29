using Gestion360.Application.Finanzas;
using Gestion360.Application.Personal;
using Gestion360.Domain;
using MediatR;

namespace Gestion360.Application.Tareas;

public sealed record Vencimiento(Guid Id, DateTime Fecha, TipoMovimiento? Personal)
{
    public IRequest<bool> Comando() => Personal.HasValue
        ? new EjecutarPagoPersonal(Personal.Value, Id, Fecha)
        : new EjecutarRecurrencia(Id, Fecha);
}
public sealed record BuscarVencimientos(DateTime Ahora) : IRequest<List<Vencimiento>>;

public sealed class Vencimientos(IDatos db) : IRequestHandler<BuscarVencimientos, List<Vencimiento>>
{
    public async Task<List<Vencimiento>> Handle(BuscarVencimientos r, CancellationToken ct)
    {
        var pendientes = await db.Listar(db.Leer<MovimientoFinanciero>().Where(m => m.Espacio == Espacio.Negocio &&
            m.Estado == EstadoRegistro.Activo && m.Origen == OrigenMovimiento.Manual && m.Recurrente && m.AnuladoEn == null &&
            m.ProximaEjecucion <= r.Ahora).Select(m => new Vencimiento(m.Id, m.ProximaEjecucion!.Value, null)), ct);
        pendientes.AddRange(await db.Listar(db.Leer<IngresoPersonal>().Where(i => i.Estado == EstadoRegistro.Activo &&
            i.ProximaEjecucion <= r.Ahora).Select(i => new Vencimiento(i.Id, i.ProximaEjecucion!.Value, TipoMovimiento.Ingreso)), ct));
        pendientes.AddRange(await db.Listar(db.Leer<GastoPersonal>().Where(g => g.Estado == EstadoRegistro.Activo &&
            g.ProximaEjecucion <= r.Ahora).Select(g => new Vencimiento(g.Id, g.ProximaEjecucion!.Value, TipoMovimiento.Egreso)), ct));
        return pendientes.OrderBy(x => x.Fecha).ThenBy(x => x.Personal).ThenBy(x => x.Id).ToList();
    }
}
