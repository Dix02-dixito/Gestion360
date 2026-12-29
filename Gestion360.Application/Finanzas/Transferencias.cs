using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Finanzas;

public sealed record ListarTransferencias : FiltrosFecha, IRequest<Pagina<TransferenciaDto>>
{
    public Guid? CuentaId { get; init; }
    public Guid? CuentaOrigenId { get; init; }
    public Guid? CuentaDestinoId { get; init; }
    public Espacio? Espacio { get; init; }
    public TipoTransferencia? Tipo { get; init; }
    public bool? Anulada { get; init; }
}
public sealed record TransferenciaDto(Guid Id, Guid CuentaOrigenId, string CuentaOrigen, Espacio EspacioOrigen,
    Guid CuentaDestinoId, string CuentaDestino, Espacio EspacioDestino, decimal Monto, string Concepto,
    DateTime Fecha, TipoTransferencia Tipo, DateTime? AnuladaEn, byte[] RowVersion);
public sealed record VerTransferencia(Guid Id) : IRequest<TransferenciaDto>;
public sealed record CrearTransferencia(Guid CuentaOrigenId, Guid CuentaDestinoId, decimal Monto, string Concepto,
    DateTimeOffset? Fecha = null, byte[]? RowVersionOrigen = null, byte[]? RowVersionDestino = null)
    : IRequest<TransferenciaDto>, ITransaccional;

public sealed class Transferencias(IDatos db, TimeProvider reloj) : IRequestHandler<VerTransferencia, TransferenciaDto>,
    IRequestHandler<ListarTransferencias, Pagina<TransferenciaDto>>, IRequestHandler<CrearTransferencia, TransferenciaDto>
{
    private static TransferenciaDto Ver(Transferencia t, Cuenta origen, Cuenta destino) =>
        new(t.Id, origen.Id, origen.Nombre, origen.Espacio, destino.Id, destino.Nombre, destino.Espacio,
            t.Monto, t.Concepto, t.Fecha, t.Tipo, t.AnuladaEn, t.RowVersion);

    private async Task<List<TransferenciaDto>> Proyectar(IQueryable<Transferencia> q, CancellationToken ct)
    {
        var items = await db.Listar(q, ct);
        if (items.Count == 0) return [];
        var ids = items.SelectMany(x => new[] { x.CuentaOrigenId, x.CuentaDestinoId }).Distinct().ToArray();
        var cuentas = (await db.Listar(db.Leer<Cuenta>(true).Where(c => ids.Contains(c.Id)), ct)).ToDictionary(c => c.Id);
        return items.Select(t => Ver(t, cuentas[t.CuentaOrigenId], cuentas[t.CuentaDestinoId])).ToList();
    }

    public async Task<Pagina<TransferenciaDto>> Handle(ListarTransferencias f, CancellationToken ct)
    {
        f.Validar("fecha", "monto", "tipo", "concepto");
        var rango = f.Fechas(reloj.GetUtcNow().UtcDateTime);
        var q = db.Leer<Transferencia>().Where(t => t.Fecha >= rango.Inicio && t.Fecha < rango.Fin);
        var cuentas = db.Leer<Cuenta>(true);
        if (f.CuentaId.HasValue) q = q.Where(t => t.CuentaOrigenId == f.CuentaId || t.CuentaDestinoId == f.CuentaId);
        if (f.CuentaOrigenId.HasValue) q = q.Where(t => t.CuentaOrigenId == f.CuentaOrigenId);
        if (f.CuentaDestinoId.HasValue) q = q.Where(t => t.CuentaDestinoId == f.CuentaDestinoId);
        if (f.Espacio.HasValue) q = q.Where(t => cuentas.Any(c => c.Espacio == f.Espacio &&
            (c.Id == t.CuentaOrigenId || c.Id == t.CuentaDestinoId)));
        if (f.Tipo.HasValue) q = q.Where(t => t.Tipo == f.Tipo);
        if (f.Anulada.HasValue) q = q.Where(t => (t.AnuladaEn != null) == f.Anulada);
        if (f.Texto.Length > 0) q = q.Where(t => t.Concepto.Contains(f.Texto) || cuentas.Any(c =>
            (c.Id == t.CuentaOrigenId || c.Id == t.CuentaDestinoId) && c.Nombre.Contains(f.Texto)));
        var orden = f.SortBy switch
        {
            "monto" => f.Orden(q, t => (double)t.Monto),
            "tipo" => f.Orden(q, t => t.Tipo),
            "concepto" => f.Orden(q, t => t.Concepto),
            _ => f.Orden(q, t => t.Fecha, true)
        };
        return f.Resultado(await Proyectar(f.Corte(orden), ct), await db.Contar(q, ct));
    }

    public async Task<TransferenciaDto> Handle(VerTransferencia r, CancellationToken ct) =>
        (await Proyectar(db.Leer<Transferencia>().Where(t => t.Id == r.Id), ct)).SingleOrDefault() ?? throw ErrorApi.NoExiste();

    public async Task<TransferenciaDto> Handle(CrearTransferencia r, CancellationToken ct)
    {
        Exigir(r.CuentaOrigenId != r.CuentaDestinoId, "cuentaDestinoId", "Selecciona una cuenta diferente de la de origen.");
        Exigir(!string.IsNullOrWhiteSpace(r.Concepto) && r.Concepto.Length <= 240, "concepto", "Indica un concepto de hasta 240 caracteres.");
        Importe(r.Monto, "monto");
        var fecha = LibroCaja.Fecha(r.Fecha, reloj.GetUtcNow().UtcDateTime);
        var origen = await db.Activo<Cuenta>(r.CuentaOrigenId, "cuentaOrigenId", ct);
        var destino = await db.Activo<Cuenta>(r.CuentaDestinoId, "cuentaDestinoId", ct);
        origen.VersionSiEnviada(r.RowVersionOrigen);
        destino.VersionSiEnviada(r.RowVersionDestino);
        Exigir(r.Monto <= origen.Saldo, "monto", "El monto supera el saldo de origen.");
        Importe(destino.Saldo + r.Monto, "monto");
        var t = Transferencia.Ejecutar(origen, destino, r.Monto, r.Concepto.Trim(), fecha);
        db.Agregar(t);
        LibroCaja.Asentar(db, origen, TipoMovimiento.Egreso, t.Monto, t.Concepto, fecha,
            OrigenMovimiento.Transferencia, transferencia: t.Id);
        LibroCaja.Asentar(db, destino, TipoMovimiento.Ingreso, t.Monto, t.Concepto, fecha,
            OrigenMovimiento.Transferencia, transferencia: t.Id);
        await db.Guardar(ct);
        return Ver(t, origen, destino);
    }
}
