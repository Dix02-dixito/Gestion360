using Gestion360.Domain;

namespace Gestion360.Infrastructure.Seed;

internal sealed partial class EscenarioDemo
{
    private void ProgramarVentasYPedidos(Producto[] productos, Cliente[] clientes)
    {
        var entregados = new Dictionary<int, Pedido>();
        for (var i = 0; i < 12; i++)
        {
            var estado = (EstadoPedido)(i % 5);
            var entrega = estado == EstadoPedido.Entregado ? ahora.AddDays(-2 - i * 3) : ahora.AddDays(i % 7);
            var fecha = entrega.AddDays(-8);
            var producto = productos[i];
            var anticipo = i is 1 or 2 or 4 or 6 or 11 ? 30m : 0;
            var pedido = Agregar(new Pedido
            {
                Numero = $"P-{i + 1:0000}",
                ClienteId = clientes[i].Id,
                Canal = (CanalPedido)(i % 4),
                Fecha = fecha,
                FechaEntrega = entrega,
                Total = producto.Precio,
                Anticipo = anticipo,
                SaldoPendiente = estado is EstadoPedido.Cancelado or EstadoPedido.Entregado ? 0 : producto.Precio - anticipo,
                Situacion = estado,
                Notas = "Recojo en Compuplaza"
            });
            Agregar(new PedidoDetalle
            {
                PedidoId = pedido.Id,
                ProductoId = producto.Id,
                Cantidad = 1,
                PrecioUnitario = producto.Precio,
                Total = producto.Precio
            });
            foreach (var paso in Enum.GetValues<EstadoPedido>())
            {
                if (estado == EstadoPedido.Cancelado && paso is not (EstadoPedido.Pendiente or EstadoPedido.Cancelado))
                    continue;
                if (paso > estado) break;
                Agregar(new PedidoHistorialEstado
                {
                    PedidoId = pedido.Id,
                    Situacion = paso,
                    Fecha = paso == EstadoPedido.Entregado ? entrega : fecha.AddHours((int)paso * 3)
                });
            }
            if (estado == EstadoPedido.Entregado) entregados.Add(i, pedido);
            if (anticipo == 0) continue;
            ProgramarCobro(pedido, fecha, MetodoPago.Yape, anticipo);
            if (estado == EstadoPedido.Cancelado)
                Agregar(new Devolucion
                {
                    PedidoId = pedido.Id,
                    Monto = anticipo,
                    Motivo = "Cancelación del pedido",
                    Solucion = SolucionDevolucion.Reembolso,
                    Fecha = fecha.AddHours(12)
                });
        }

        for (var i = 0; i < 50; i++)
        {
            var fecha = ahora.AddDays(-2 - 3 * i);
            var producto = productos[i % productos.Length];
            var pedido = entregados.GetValueOrDefault(i);
            var cantidad = i % 6 == 0 ? 2 : 1;
            var subtotal = producto.Precio * cantidad;
            var descuento = i % 7 == 0 ? 5m : 0m;
            var total = subtotal - descuento;
            var imponible = decimal.Round(total / 1.18m, 2, MidpointRounding.AwayFromZero);
            var credito = i is 0 or 2 or 9 or 15 or 20;
            var cobrado = credito ? decimal.Round(total / 2, 2) : total;
            var venta = Agregar(new Venta
            {
                Numero = $"B001-{50 - i:000000}",
                Fecha = fecha,
                PedidoId = pedido?.Id,
                ClienteId = !credito && i % 11 == 0 ? null : clientes[i % clientes.Length].Id,
                Subtotal = subtotal,
                Descuento = descuento,
                BaseImponible = imponible,
                Igv = total - imponible,
                Total = total,
                SaldoPendiente = total - cobrado,
                MontoRecibido = cobrado,
                Situacion = credito ? EstadoVenta.Parcial : EstadoVenta.Pagada,
                Metodo = (MetodoPago)(i % 5),
                Vencimiento = credito ? fecha.AddDays(15) : null
            });
            Agregar(new VentaDetalle
            {
                VentaId = venta.Id,
                ProductoId = producto.Id,
                Cantidad = cantidad,
                PrecioUnitario = producto.Precio,
                CostoUnitario = producto.Costo,
                Total = total,
                Descuento = descuento
            });
            _agenda.Add((fecha, () => MoverStock(producto, -cantidad, TipoMovimientoInventario.SalidaVenta, fecha, venta)));
            ProgramarCobro(venta, fecha, venta.Metodo, cobrado);
            if (i is 5 or 12 or 22)
            {
                var devolucion = Agregar(new Devolucion
                {
                    VentaId = venta.Id,
                    ProductoId = producto.Id,
                    Fecha = fecha.AddDays(1),
                    Cantidad = 1,
                    Monto = total / cantidad,
                    Motivo = "Cambio de modelo, empaque intacto",
                    ReingresarStock = true,
                    Solucion = SolucionDevolucion.Reembolso,
                    Situacion = i == 5 ? EstadoDevolucion.EnRevision : EstadoDevolucion.Aprobada,
                    ResueltaEn = i == 5 ? null : fecha.AddDays(2)
                });
                if (devolucion.ResueltaEn is DateTime resolucion)
                    _agenda.Add((resolucion, () =>
                    {
                        MoverStock(producto, 1, TipoMovimientoInventario.DevolucionCliente, resolucion, devolucion);
                        RegistrarCaja(_cuentas[0], resolucion, TipoMovimiento.Egreso, devolucion.Monto,
                            $"Reembolso {venta.Numero}", devolucion, _rubros[3]);
                    }
                    ));
            }
        }
    }

    private void ProgramarCobro(Entidad documento, DateTime fecha, MetodoPago metodo, decimal monto)
    {
        var cuenta = metodo switch
        {
            MetodoPago.Efectivo => _cuentas[1],
            MetodoPago.Yape => _cuentas[2],
            _ => _cuentas[0]
        };
        var cobro = Agregar(new Cobro
        {
            PedidoId = (documento as Pedido)?.Id,
            VentaId = (documento as Venta)?.Id,
            EsAnticipo = documento is Pedido,
            Fecha = fecha,
            CuentaId = cuenta.Id,
            Metodo = metodo,
            Monto = monto
        });
        var descripcion = documento is Pedido p ? $"Anticipo {p.Numero}" : $"Venta {((Venta)documento).Numero}";
        _agenda.Add((fecha, () => RegistrarCaja(cuenta, fecha, TipoMovimiento.Ingreso,
            monto, descripcion, cobro, _rubros[0])));
    }
}
