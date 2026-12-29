using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Abastecimiento;

public sealed record ItemCompra(TipoLineaCompra? Tipo, decimal Cantidad, decimal CostoUnitario,
    Guid? ProductoId = null, Guid? MateriaPrimaId = null);
public sealed record CrearCompra(Guid ProveedorId, string Comprobante, CondicionCompra? Condicion, List<ItemCompra> Items,
    Guid? CuentaId = null, DateTimeOffset? Fecha = null) : IRequest<CompraDto>, ITransaccional;
public sealed record AnularCompra(Guid Id) : IRequest<CompraDto>, ITransaccional;
public sealed record VerCompra(Guid Id) : IRequest<CompraDto>;
public sealed record ListarCompras : FiltrosFecha, IRequest<Pagina<CompraResumenDto>>
{
    public Guid? ProveedorId { get; init; }
    public CondicionCompra? Condicion { get; init; }
    public EstadoCompra? Estado { get; init; }
}
public sealed record CompraResumenDto(Guid Id, Guid ProveedorId, string Proveedor, string Comprobante, DateTime Fecha,
    CondicionCompra Condicion, decimal Total, EstadoCompra Estado, Guid? AdjuntoId, byte[] RowVersion);
public sealed record LineaCompraDto(TipoLineaCompra Tipo, Guid? ProductoId, Guid? MateriaPrimaId, string Nombre,
    decimal Cantidad, decimal CostoUnitario, decimal Total);
public sealed record CompraDto(Guid Id, Guid ProveedorId, string Proveedor, string Comprobante, DateTime Fecha,
    CondicionCompra Condicion, decimal Total, EstadoCompra Estado, Guid? CuentaId, Guid? AdjuntoId,
    DateTime? AnuladaEn, Guid? CuentaPorPagarId, DateTime? Vencimiento, decimal SaldoPendiente,
    List<LineaCompraDto> Items, List<PagoProveedorDto> Pagos, byte[] RowVersion);

public sealed class Compras(IDatos db, TimeProvider reloj) : IRequestHandler<CrearCompra, CompraDto>,
    IRequestHandler<VerCompra, CompraDto>, IRequestHandler<AnularCompra, CompraDto>,
    IRequestHandler<ListarCompras, Pagina<CompraResumenDto>>
{
    public async Task<Pagina<CompraResumenDto>> Handle(ListarCompras f, CancellationToken ct)
    {
        f.Validar("fecha", "comprobante", "total", "proveedor", "estado");
        var rango = f.Fechas(reloj.GetUtcNow().UtcDateTime);
        var q = db.Leer<Compra>().Where(c => c.Fecha >= rango.Inicio && c.Fecha < rango.Fin);
        if (f.ProveedorId.HasValue) q = q.Where(c => c.ProveedorId == f.ProveedorId);
        if (f.Condicion.HasValue) q = q.Where(c => c.Condicion == f.Condicion);
        if (f.Estado.HasValue) q = q.Where(c => c.Situacion == f.Estado);
        if (f.Texto.Length > 0) q = q.Where(c => c.Comprobante.Contains(f.Texto) || c.NombreProveedor!.Contains(f.Texto));
        var orden = f.SortBy switch
        {
            "total" => f.Orden(q, c => (double)c.Total),
            "proveedor" => f.Orden(q, c => c.NombreProveedor),
            "comprobante" => f.Orden(q, c => c.Comprobante),
            "estado" => f.Orden(q, c => c.Situacion),
            _ => f.Orden(q, c => c.Fecha, true)
        };
        return f.Resultado(await db.Listar(f.Corte(orden).Select(c => new CompraResumenDto(c.Id, c.ProveedorId,
            c.NombreProveedor!, c.Comprobante, c.Fecha, c.Condicion, c.Total, c.Situacion, c.AdjuntoId, c.RowVersion)), ct),
            await db.Contar(q, ct));
    }

    public async Task<CompraDto> Handle(VerCompra r, CancellationToken ct)
    {
        var c = await db.Exigir(db.Leer<Compra>().Where(x => x.Id == r.Id), ct);
        var lineas = await db.Listar(db.Leer<CompraDetalle>().Where(x => x.CompraId == c.Id).OrderBy(x => x.NombreArticulo)
            .Select(x => new LineaCompraDto(x.Tipo, x.ProductoId, x.MateriaPrimaId, x.NombreArticulo!, x.Cantidad, x.CostoUnitario, x.Total)), ct);
        var deuda = await db.Primero(db.Leer<CuentaPorPagar>().Where(d => d.CompraId == c.Id), ct);
        List<PagoProveedorDto> pagos = deuda == null ? [] : await db.Listar(db.Leer<PagoProveedor>()
            .Where(p => p.CuentaPorPagarId == deuda.Id).OrderBy(p => p.Fecha)
            .Select(p => new PagoProveedorDto(p.Id, p.CuentaPorPagarId, p.CuentaId, p.Fecha, p.Monto, p.AnuladoEn)), ct);
        return new(c.Id, c.ProveedorId, c.NombreProveedor!, c.Comprobante, c.Fecha, c.Condicion, c.Total,
            c.Situacion, c.CuentaId, c.AdjuntoId, c.AnuladaEn, deuda?.Id, deuda?.Vencimiento, deuda?.SaldoPendiente ?? 0,
            lineas, pagos, c.RowVersion);
    }

    public async Task<CompraDto> Handle(CrearCompra r, CancellationToken ct)
    {
        Exigir(!string.IsNullOrWhiteSpace(r.Comprobante) && r.Comprobante.Length <= 200, "comprobante", "Indica un comprobante de hasta 200 caracteres.");
        var comprobante = r.Comprobante.Trim().ToUpperInvariant();
        var condicion = r.Condicion ?? throw ErrorApi.CampoInvalido("condicion", "Selecciona la condición de pago.");
        Exigir((condicion == CondicionCompra.Contado) == r.CuentaId.HasValue, "cuentaId", "Solo las compras al contado requieren una cuenta.");
        var fecha = r.Fecha?.UtcDateTime ?? reloj.GetUtcNow().UtcDateTime;
        Exigir(fecha.Year is >= 2 and <= 9998, "fecha", "Fecha de compra fuera de rango.");
        var proveedor = await db.Activo<Proveedor>(r.ProveedorId, "proveedorId", ct);
        if (await db.Contar(db.Leer<Compra>(true).Where(x => x.ProveedorId == r.ProveedorId && x.Comprobante == comprobante), ct) > 0)
            throw new ErrorApi(409, "El comprobante ya se registró para este proveedor.");
        var id = Guid.NewGuid();
        var total = await RegistrarLineas(id, fecha, r.Items, ct);
        var compra = new Compra
        {
            Id = id,
            ProveedorId = proveedor.Id,
            NombreProveedor = proveedor.RazonSocial,
            Comprobante = comprobante,
            Fecha = fecha,
            Condicion = condicion,
            CuentaId = r.CuentaId,
            Total = total
        };
        db.Agregar(compra);
        if (condicion == CondicionCompra.Contado)
            await PagosProveedor.Egreso(db, r.CuentaId!.Value, total, fecha, compra, null, ct);
        else
        {
            db.MarcarCambio(proveedor);
            db.Agregar(new CuentaPorPagar
            {
                CompraId = id,
                Total = total,
                SaldoPendiente = total,
                Vencimiento = fecha.AddDays(condicion == CondicionCompra.Credito15 ? 15 : 30)
            });
        }
        await db.Guardar(ct);
        return await Handle(new VerCompra(id), ct);
    }

    private async Task<decimal> RegistrarLineas(Guid id, DateTime fecha, List<ItemCompra> items, CancellationToken ct)
    {
        if (items is not { Count: > 0 and <= 200 } || items.Any(i => i == null))
            throw ErrorApi.CampoInvalido("items", "Incluye entre 1 y 200 líneas válidas.");
        var ids = items.Select(i => i.ProductoId ?? i.MateriaPrimaId ?? Guid.Empty).ToArray();
        var productos = (await db.Listar(db.Consultar<Producto>().Where(p => ids.Contains(p.Id) && p.Estado == EstadoRegistro.Activo), ct)).ToDictionary(x => x.Id);
        var materias = (await db.Listar(db.Consultar<MateriaPrima>().Where(m => ids.Contains(m.Id) && m.Estado == EstadoRegistro.Activo), ct)).ToDictionary(x => x.Id);
        var vistos = new HashSet<(TipoLineaCompra, Guid)>();
        decimal total = 0;
        for (int i = 0; i < items.Count; i++)
        {
            var l = items[i];
            var campo = $"items[{i}]";
            var tipo = l.Tipo ?? throw ErrorApi.CampoInvalido(campo + ".tipo", "Selecciona el tipo de artículo.");
            Exigir(vistos.Add((tipo, ids[i])), campo, "Agrupa las cantidades de un mismo artículo.");
            Importe(l.CostoUnitario, campo + ".costoUnitario");
            string nombre;
            if (tipo == TipoLineaCompra.Producto && l.MateriaPrimaId == null && productos.TryGetValue(ids[i], out var p))
            {
                MateriasPrimas.Cantidad(l.Cantidad, UnidadMedida.und, campo + ".cantidad");
                Exigir(l.Cantidad <= int.MaxValue, campo + ".cantidad", "Cantidad fuera de rango.");
                db.Stock(p, (int)l.Cantidad, TipoMovimientoInventario.EntradaCompra, fecha, compra: id, costo: l.CostoUnitario);
                nombre = p.Nombre;
            }
            else if (tipo == TipoLineaCompra.MateriaPrima && l.ProductoId == null && materias.TryGetValue(ids[i], out var m))
            {
                MateriasPrimas.Cantidad(l.Cantidad, m.Unidad, campo + ".cantidad");
                db.Stock(m, l.Cantidad, TipoMovimientoInventario.EntradaCompra, fecha, compra: id, costo: l.CostoUnitario);
                nombre = m.Nombre;
            }
            else throw ErrorApi.CampoInvalido(campo, "Selecciona solo un artículo activo del tipo indicado.");
            Exigir(l.Cantidad <= 9999999999999999.99m / l.CostoUnitario, campo, "El importe excede el límite.");
            var importe = CalculoVenta.Redondear(l.Cantidad * l.CostoUnitario);
            Exigir(importe > 0, campo, "La línea debe sumar al menos un céntimo.");
            db.Agregar(new CompraDetalle
            {
                CompraId = id,
                Tipo = tipo,
                ProductoId = l.ProductoId,
                MateriaPrimaId = l.MateriaPrimaId,
                NombreArticulo = nombre,
                Cantidad = l.Cantidad,
                CostoUnitario = l.CostoUnitario,
                Total = importe
            });
            total += importe;
        }
        Importe(total, "items");
        return total;
    }

    public async Task<CompraDto> Handle(AnularCompra r, CancellationToken ct)
    {
        var c = await db.Exigir(db.Consultar<Compra>().Where(x => x.Id == r.Id), ct);
        if (c.Situacion != EstadoCompra.Registrada) throw new ErrorApi(409, "La compra ya fue anulada.");
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var detalles = await db.Listar(db.Leer<CompraDetalle>().Where(x => x.CompraId == c.Id), ct);
        var ids = detalles.Select(x => x.ProductoId ?? x.MateriaPrimaId!.Value).ToArray();
        var productos = (await db.Listar(db.ConArchivados<Producto>().Where(x => ids.Contains(x.Id)), ct)).ToDictionary(x => x.Id);
        var materias = (await db.Listar(db.ConArchivados<MateriaPrima>().Where(x => ids.Contains(x.Id)), ct)).ToDictionary(x => x.Id);
        foreach (var d in detalles)
        {
            if (d.ProductoId is Guid pid)
                db.Stock(productos[pid], -(int)d.Cantidad, TipoMovimientoInventario.AnulacionCompra, ahora, compra: c.Id, costo: d.CostoUnitario);
            else
                db.Stock(materias[d.MateriaPrimaId!.Value], -d.Cantidad, TipoMovimientoInventario.AnulacionCompra, ahora, compra: c.Id, costo: d.CostoUnitario);
        }
        if (c.Condicion == CondicionCompra.Contado)
            await PagosProveedor.Revertir(db, c, null, ahora, ct);
        else
        {
            var deuda = await db.Exigir(db.Consultar<CuentaPorPagar>().Where(d => d.CompraId == c.Id), ct);
            var pagos = await db.Listar(db.Consultar<PagoProveedor>().Where(p => p.CuentaPorPagarId == deuda.Id && p.AnuladoEn == null), ct);
            foreach (var pago in pagos)
            {
                await PagosProveedor.Revertir(db, c, pago, ahora, ct);
                pago.AnuladoEn = ahora;
            }
            deuda.Estado = EstadoRegistro.Inactivo;
            deuda.SaldoPendiente = 0;
            deuda.PagadaEn = null;
        }
        c.Situacion = EstadoCompra.Anulada;
        c.AnuladaEn = ahora;
        await db.Guardar(ct);
        return await Handle(new VerCompra(c.Id), ct);
    }
}
