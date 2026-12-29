using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Comercio;

public sealed record FiltrosMovimientos : FiltrosFecha
{
    public Guid? ProductoId { get; init; }
    public Guid? MateriaPrimaId { get; init; }
    public TipoMovimientoInventario? Tipo { get; init; }
}
public sealed record MovimientoStockDto(Guid Id, DateTime Fecha, Guid? ProductoId, Guid? MateriaPrimaId, string Nombre,
    TipoMovimientoInventario Tipo, decimal Cantidad, decimal StockResultante, decimal CostoUnitario, Guid ReferenciaId,
    MotivoAjuste? Motivo, string? Observacion);
public sealed record ListarMovimientos(FiltrosMovimientos Filtros) : IRequest<Pagina<MovimientoStockDto>>;
public sealed record AjustarStock(Guid ProductoId, bool? Aumentar, int Cantidad, MotivoAjuste? Motivo,
    string? Observacion = null, byte[]? RowVersion = null) : IRequest<AjusteDto>, ITransaccional;
public sealed record AjusteDto(Guid Id, Guid ProductoId, int Stock, byte[] RowVersion);

public sealed class Inventario(IDatos db, TimeProvider reloj) :
    IRequestHandler<ListarMovimientos, Pagina<MovimientoStockDto>>, IRequestHandler<AjustarStock, AjusteDto>
{
    public Task<Pagina<MovimientoStockDto>> Handle(ListarMovimientos r, CancellationToken ct) =>
        Listar(db, r.Filtros, reloj.GetUtcNow().UtcDateTime, ct);

    internal static async Task<Pagina<MovimientoStockDto>> Listar(IDatos db, FiltrosMovimientos f, DateTime ahora, CancellationToken ct)
    {
        f.Validar("fecha", "tipo", "cantidad");
        var rango = f.Fechas(ahora);
        var productos = db.Leer<Producto>(true);
        var materiales = db.Leer<MateriaPrima>(true);
        var ajustes = db.Leer<AjusteInventario>();
        var q = db.Leer<MovimientoInventario>().Where(m => m.Fecha >= rango.Inicio && m.Fecha < rango.Fin);
        if (f.ProductoId.HasValue) q = q.Where(m => m.ProductoId == f.ProductoId);
        if (f.MateriaPrimaId.HasValue) q = q.Where(m => m.MateriaPrimaId == f.MateriaPrimaId);
        if (f.Tipo.HasValue) q = q.Where(m => m.Tipo == f.Tipo);
        if (f.Texto.Length > 0)
            q = q.Where(m => productos.Any(p => p.Id == m.ProductoId && (p.Nombre.Contains(f.Texto) || p.Sku.Contains(f.Texto))) ||
                materiales.Any(p => p.Id == m.MateriaPrimaId && p.Nombre.Contains(f.Texto)));
        var orden = f.SortBy switch
        {
            "tipo" => f.Orden(q, m => m.Tipo),
            "cantidad" => f.Orden(q, m => (double)m.Cantidad),
            _ => f.Orden(q, m => m.Fecha, true)
        };
        var items = await db.Listar(f.Corte(orden).Select(m => new MovimientoStockDto(m.Id, m.Fecha,
            m.ProductoId, m.MateriaPrimaId,
            productos.Where(p => p.Id == m.ProductoId).Select(p => p.Nombre).FirstOrDefault() ??
                materiales.Where(p => p.Id == m.MateriaPrimaId).Select(p => p.Nombre).First(),
            m.Tipo, m.Cantidad, m.StockResultante, m.CostoUnitario,
            m.VentaId ?? m.CompraId ?? m.AjusteId ?? m.DevolucionId ?? m.LoteId!.Value,
            ajustes.Where(a => a.Id == m.AjusteId).Select(a => (MotivoAjuste?)a.Motivo).FirstOrDefault(),
            ajustes.Where(a => a.Id == m.AjusteId).Select(a => a.Observacion).FirstOrDefault())), ct);
        return f.Resultado(items, await db.Contar(q, ct));
    }

    public async Task<AjusteDto> Handle(AjustarStock r, CancellationToken ct)
    {
        Exigir(r.Cantidad > 0, "cantidad", "La cantidad debe ser positiva.");
        Exigir(r.Aumentar.HasValue, "aumentar", "Indica la dirección del ajuste.");
        Exigir(r.Motivo.HasValue, "motivo", "Indica un motivo.");
        Exigir(r.Observacion?.Length is not > 240, "observacion", "El máximo es de 240 caracteres.");
        var p = await db.Activo<Producto>(r.ProductoId, "productoId", ct);
        p.VersionSiEnviada(r.RowVersion);
        var ajuste = new AjusteInventario
        {
            ProductoId = p.Id,
            Cantidad = r.Cantidad,
            Aumentar = r.Aumentar!.Value,
            Motivo = r.Motivo!.Value,
            Fecha = reloj.GetUtcNow().UtcDateTime,
            Observacion = r.Observacion
        };
        db.Agregar(ajuste);
        db.Stock(p, ajuste.Aumentar ? r.Cantidad : -r.Cantidad,
            ajuste.Aumentar ? TipoMovimientoInventario.AjustePositivo : TipoMovimientoInventario.AjusteNegativo,
            ajuste.Fecha, ajuste: ajuste.Id);
        await db.Guardar(ct);
        return new(ajuste.Id, p.Id, p.Stock, p.RowVersion);
    }
}
