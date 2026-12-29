using Gestion360.Application.Finanzas;
using Gestion360.Domain;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Comercio;

public sealed record ItemComercial(Guid ProductoId, int Cantidad);
internal sealed record Linea(Producto Producto, int Cantidad, decimal Precio);
internal sealed record Documento(List<Linea> Lineas, CalculoVenta Importes, bool ConIgv);

internal static class Operaciones
{
    public static async Task<Documento> Preparar(IDatos db, List<ItemComercial> items, decimal descuento, bool conIgv,
        CancellationToken ct, IReadOnlyDictionary<Guid, decimal>? precios = null)
    {
        Exigir(items is { Count: > 0 and <= 250 } && items.All(i => i != null && i.Cantidad is > 0 and <= 1000000),
            "items", "Incluye entre 1 y 250 líneas con cantidades enteras positivas de hasta un millón.");
        var ids = items.Select(i => i.ProductoId).ToArray();
        Exigir(ids.Distinct().Count() == ids.Length, "items", "Agrupa cada producto en una sola línea.");
        var productos = (await db.Listar(db.Consultar<Producto>().Where(p => ids.Contains(p.Id) &&
            p.Estado == EstadoRegistro.Activo), ct)).ToDictionary(p => p.Id);
        Exigir(productos.Count == ids.Length, "items", "Hay productos inexistentes o inactivos.");
        var lineas = items.Select(i => new Linea(productos[i.ProductoId], i.Cantidad,
            precios?[i.ProductoId] ?? productos[i.ProductoId].Precio)).ToList();
        var importes = lineas.Select(l => l.Precio * l.Cantidad).ToList();
        Importe(importes.Sum(), "items");
        Importe(descuento, "descuento", true);
        Exigir(descuento <= importes.Sum(), "descuento", "El descuento no puede superar el subtotal.");
        var calculo = CalculoVenta.Calcular(importes, descuento, conIgv);
        Importe(calculo.Total, "total", true);
        return new(lineas, calculo, conIgv);
    }

    public static Venta Vender(IDatos db, Documento doc, Cliente? cliente, DateTime fecha, MetodoPago metodo,
        decimal recibido, decimal saldo, DateTime? vencimiento, Guid? pedidoId = null)
    {
        var calculo = doc.Importes;
        var venta = new Venta
        {
            Numero = $"V-{fecha:yyyyMMdd}-{Guid.NewGuid():N}"[..22].ToUpperInvariant(),
            ClienteId = cliente?.Id,
            NombreCliente = cliente?.Nombre ?? "Cliente mostrador",
            PedidoId = pedidoId,
            Fecha = fecha,
            Metodo = metodo,
            MontoRecibido = recibido,
            Vuelto = Math.Max(0, recibido - calculo.Total),
            PreciosConIgv = doc.ConIgv,
            Subtotal = calculo.Subtotal,
            Descuento = calculo.Descuento,
            Total = calculo.Total,
            BaseImponible = calculo.BaseImponible,
            Igv = calculo.Igv,
            SaldoPendiente = saldo,
            Situacion = saldo == 0 ? EstadoVenta.Pagada : EstadoVenta.Parcial,
            Vencimiento = saldo > 0 ? vencimiento : null
        };
        db.Agregar(venta);
        for (var i = 0; i < doc.Lineas.Count; i++)
        {
            var (p, cantidad, precio) = doc.Lineas[i];
            db.Stock(p, -cantidad, TipoMovimientoInventario.SalidaVenta, fecha, venta: venta.Id);
            db.Agregar(new VentaDetalle
            {
                ProductoId = p.Id,
                VentaId = venta.Id,
                NombreProducto = p.Nombre,
                Cantidad = cantidad,
                PrecioUnitario = precio,
                CostoUnitario = p.Costo,
                Descuento = calculo.Lineas[i].Descuento,
                Total = calculo.Lineas[i].Total
            });
        }
        return venta;
    }

    public static async Task<Cobro> Cobrar(IDatos db, Cuenta cuenta, decimal monto, DateTime fecha, MetodoPago metodo,
        CancellationToken ct, Venta? venta = null, Pedido? pedido = null, bool anticipo = false)
    {
        var cobro = new Cobro
        {
            VentaId = venta?.Id,
            PedidoId = pedido?.Id,
            CuentaId = cuenta.Id,
            Fecha = fecha,
            Monto = monto,
            Metodo = metodo,
            EsAnticipo = anticipo
        };
        db.Agregar(cobro);
        cuenta.AplicarMonto(TipoMovimiento.Ingreso, monto);
        Importe(cuenta.Saldo, "saldo");
        db.Agregar(new MovimientoFinanciero
        {
            CuentaId = cuenta.Id,
            Espacio = Espacio.Negocio,
            Fecha = fecha,
            Monto = monto,
            SaldoResultante = cuenta.Saldo,
            Tipo = TipoMovimiento.Ingreso,
            Origen = OrigenMovimiento.Cobro,
            CobroId = cobro.Id,
            CategoriaFinancieraId = await LibroCaja.CategoriaAutomatica(db, TipoMovimiento.Ingreso, "Ventas y anticipos", ct),
            Descripcion = $"{(anticipo ? "Anticipo" : "Cobro")} {venta?.Numero ?? pedido!.Numero}"
        });
        return cobro;
    }

    public static async Task Egreso(IDatos db, Cuenta cuenta, decimal monto, DateTime fecha, string descripcion,
        CancellationToken ct, Guid? devolucionId = null, Guid? original = null)
    {
        Exigir(cuenta.Saldo >= monto, "cuentaId", "Saldo insuficiente para efectuar la devolución.");
        cuenta.AplicarMonto(TipoMovimiento.Egreso, monto);
        db.Agregar(new MovimientoFinanciero
        {
            CuentaId = cuenta.Id,
            Espacio = Espacio.Negocio,
            Fecha = fecha,
            Monto = monto,
            SaldoResultante = cuenta.Saldo,
            Tipo = TipoMovimiento.Egreso,
            Origen = original == null ? OrigenMovimiento.Devolucion : OrigenMovimiento.Anulacion,
            MovimientoOrigenId = original,
            DevolucionId = devolucionId,
            CategoriaFinancieraId = devolucionId == null ? null :
                await LibroCaja.CategoriaAutomatica(db, TipoMovimiento.Egreso, "Devoluciones", ct),
            Descripcion = descripcion
        });
    }
}
