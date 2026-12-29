using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;

namespace Gestion360.Application.Finanzas;

public enum EstadoMovimiento { Vigente, Anulado, Reversion }
public sealed record FiltrosCaja : FiltrosFecha
{
    public Guid? CuentaId { get; init; }
    public Guid? CategoriaId { get; init; }
    public TipoMovimiento? Tipo { get; init; }
    public OrigenMovimiento? Origen { get; init; }
    public EstadoMovimiento? Estado { get; init; }
    public bool? Recurrente { get; init; }
}
public sealed record MovimientoDto(Guid Id, DateTime Fecha, Guid CuentaId, string Cuenta, Espacio Espacio,
    TipoMovimiento Tipo, OrigenMovimiento Origen, string Descripcion, decimal Monto, decimal SaldoResultante,
    Guid? CategoriaId, string? Categoria, Guid? ComprobanteId, bool Recurrente, DateTime? ProximaEjecucion,
    EstadoMovimiento Estado, DateTime? AnuladoEn, Guid? ReferenciaId, TipoTransferencia? TipoTransferencia, byte[] RowVersion);
public sealed record ListarCaja(FiltrosCaja Filtros, Guid? IdCuenta = null) : IRequest<Pagina<MovimientoDto>>;

public sealed class Movimientos(IDatos db, TimeProvider reloj) : IRequestHandler<ListarCaja, Pagina<MovimientoDto>>
{
    internal static async Task<List<MovimientoDto>> Proyectar(IDatos db, IQueryable<MovimientoFinanciero> q, CancellationToken ct)
    {
        var cuentas = db.Leer<Cuenta>(true);
        var categorias = db.Leer<CategoriaFinanciera>(true);
        var personales = db.Leer<CategoriaPersonal>(true);
        var transferencias = db.Leer<Transferencia>();
        return await db.Listar(q.Select(m => new MovimientoDto(m.Id, m.Fecha, m.CuentaId,
            cuentas.Where(c => c.Id == m.CuentaId).Select(c => c.Nombre).First(), m.Espacio, m.Tipo, m.Origen,
            m.Descripcion, m.Monto, m.SaldoResultante, m.CategoriaFinancieraId ?? m.CategoriaPersonalId,
            categorias.Where(c => c.Id == m.CategoriaFinancieraId).Select(c => c.Nombre).FirstOrDefault() ??
                personales.Where(c => c.Id == m.CategoriaPersonalId).Select(c => c.Nombre).FirstOrDefault(),
            m.ComprobanteId, m.Recurrente, m.ProximaEjecucion,
            m.AnuladoEn != null ? EstadoMovimiento.Anulado : m.Origen == OrigenMovimiento.Anulacion
                ? EstadoMovimiento.Reversion : EstadoMovimiento.Vigente, m.AnuladoEn,
            m.TransferenciaId ?? m.CobroId ?? m.CompraId ?? m.PagoProveedorId ?? m.DevolucionId ??
                m.IngresoPersonalId ?? m.GastoPersonalId ?? m.MovimientoOrigenId,
            transferencias.Where(t => t.Id == m.TransferenciaId).Select(t => (TipoTransferencia?)t.Tipo).FirstOrDefault(),
            m.RowVersion)), ct);
    }

    internal static async Task<MovimientoDto> Ver(IDatos db, Guid id, CancellationToken ct) =>
        (await Proyectar(db, db.Leer<MovimientoFinanciero>().Where(m => m.Id == id), ct)).Single();

    public async Task<Pagina<MovimientoDto>> Handle(ListarCaja r, CancellationToken ct)
    {
        var f = r.Filtros;
        f.Validar("fecha", "createdAt", "monto", "tipo", "descripcion", "saldoResultante");
        var rango = f.Fechas(reloj.GetUtcNow().UtcDateTime);
        var q = db.Leer<MovimientoFinanciero>().Where(m => m.Fecha >= rango.Inicio && m.Fecha < rango.Fin);
        if (r.IdCuenta.HasValue)
        {
            Reglas.Exigir(!f.CuentaId.HasValue || f.CuentaId == r.IdCuenta, "cuentaId", "La cuenta debe coincidir con la de la ruta.");
            await db.Exigir(db.Leer<Cuenta>(true).Where(c => c.Id == r.IdCuenta), ct);
            q = q.Where(m => m.CuentaId == r.IdCuenta);
        }
        else q = q.Where(m => m.Espacio == Espacio.Negocio);
        if (f.CuentaId.HasValue) q = q.Where(m => m.CuentaId == f.CuentaId);
        if (f.CategoriaId.HasValue) q = q.Where(m => m.CategoriaFinancieraId == f.CategoriaId || m.CategoriaPersonalId == f.CategoriaId);
        if (f.Tipo.HasValue) q = q.Where(m => m.Tipo == f.Tipo);
        if (f.Origen.HasValue) q = q.Where(m => m.Origen == f.Origen);
        if (f.Recurrente.HasValue) q = q.Where(m => m.Recurrente == f.Recurrente);
        q = f.Estado switch
        {
            EstadoMovimiento.Vigente => q.Where(m => m.AnuladoEn == null && m.Origen != OrigenMovimiento.Anulacion),
            EstadoMovimiento.Anulado => q.Where(m => m.AnuladoEn != null),
            EstadoMovimiento.Reversion => q.Where(m => m.Origen == OrigenMovimiento.Anulacion),
            _ => q
        };
        if (f.Texto.Length > 0)
        {
            var cuentas = db.Leer<Cuenta>(true);
            q = q.Where(m => m.Descripcion.Contains(f.Texto) || cuentas.Any(c => c.Id == m.CuentaId && c.Nombre.Contains(f.Texto)));
        }
        var orden = f.SortBy switch
        {
            "tipo" => f.Orden(q, x => x.Tipo),
            "descripcion" => f.Orden(q, x => x.Descripcion),
            "monto" => f.Orden(q, x => (double)x.Monto),
            "saldoResultante" => f.Orden(q, x => (double)x.SaldoResultante),
            "createdAt" => f.Orden(q, x => x.CreatedAt, true),
            _ => f.Orden(q, x => x.Fecha, true)
        };
        return f.Resultado(await Proyectar(db, f.Corte(orden), ct), await db.Contar(q, ct));
    }
}
