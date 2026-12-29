using Gestion360.Domain;

namespace Gestion360.Infrastructure.Seed;

internal sealed partial class EscenarioDemo
{
    private void ProgramarCompras(Producto[] productos, Proveedor[] proveedores)
    {
        int[] dias = [152, 148, 143, 139, 135, 129, 40, 9, 4];
        for (var i = 0; i < dias.Length; i++)
        {
            var producto = productos[i];
            var fecha = ahora.AddDays(-dias[i]);
            var condicion = i switch
            {
                1 or 7 => CondicionCompra.Credito15,
                6 or 8 => CondicionCompra.Credito30,
                _ => CondicionCompra.Contado
            };
            var compra = Agregar(new Compra
            {
                ProveedorId = producto.ProveedorId!.Value,
                NombreProveedor = proveedores.Single(x => x.Id == producto.ProveedorId).RazonSocial,
                Comprobante = $"F001-{i + 1:000000}",
                Fecha = fecha,
                Condicion = condicion,
                CuentaId = condicion == CondicionCompra.Contado ? _cuentas[0].Id : null,
                Total = 6 * producto.Costo
            });
            Agregar(new CompraDetalle
            {
                CompraId = compra.Id,
                Tipo = TipoLineaCompra.Producto,
                NombreArticulo = producto.Nombre,
                ProductoId = producto.Id,
                Cantidad = 6,
                CostoUnitario = producto.Costo,
                Total = compra.Total
            });
            _agenda.Add((fecha, () =>
            {
                MoverStock(producto, 6, TipoMovimientoInventario.EntradaCompra, fecha, compra);
                if (compra.CuentaId != null)
                    RegistrarCaja(_cuentas[0], fecha, TipoMovimiento.Egreso, compra.Total, compra.Comprobante, compra, _rubros[1]);
            }
            ));

            if (condicion == CondicionCompra.Contado) continue;
            var deuda = Agregar(new CuentaPorPagar
            {
                CompraId = compra.Id,
                Vencimiento = fecha.AddDays(condicion == CondicionCompra.Credito15 ? 15 : 30),
                Total = compra.Total,
                SaldoPendiente = compra.Total
            });
            if (i is 1 or 7)
            {
                var pago = Agregar(new PagoProveedor
                {
                    CuentaPorPagarId = deuda.Id,
                    CuentaId = _cuentas[0].Id,
                    Fecha = fecha.AddDays(3),
                    Monto = i == 1 ? compra.Total : compra.Total / 2
                });
                deuda.AplicarPago(pago.Monto, pago.Fecha);
                _agenda.Add((pago.Fecha, () => RegistrarCaja(_cuentas[0], pago.Fecha, TipoMovimiento.Egreso,
                    pago.Monto, $"Pago de {compra.Comprobante}", pago, _rubros[1])));
            }
        }

        var ajuste = Agregar(new AjusteInventario
        {
            ProductoId = productos[8].Id,
            Cantidad = 1,
            Motivo = MotivoAjuste.Muestra,
            Observacion = "Grips de exhibición",
            Fecha = ahora.AddDays(-2)
        });
        _agenda.Add((ajuste.Fecha, () => MoverStock(productos[8], -1,
            TipoMovimientoInventario.AjusteNegativo, ajuste.Fecha, ajuste)));
    }

    private void ProgramarProduccion(Proveedor[] proveedores, Producto[] productos)
    {
        MateriaPrima Insumo(string nombre, decimal costo, int stock, UnidadMedida unidad, int proveedor) =>
            Agregar(new MateriaPrima
            {
                Nombre = nombre,
                Costo = costo,
                StockInicial = stock,
                StockMinimo = stock / 5,
                Unidad = unidad,
                ProveedorId = proveedores[proveedor].Id
            });

        var polo = Insumo("Polo algodón 30/1", 16, 50, UnidadMedida.und, 4);
        var polera = Insumo("Polera franela", 42, 50, UnidadMedida.und, 4);
        var film = Insumo("Film DTF", 10, 20, UnidadMedida.m, 5);
        var tinta = Insumo("Tinta DTF CMYK", 0.10m, 500, UnidadMedida.g, 5);
        var polvo = Insumo("Polvo termoadhesivo", 0.05m, 350, UnidadMedida.g, 5);

        (MateriaPrima Material, int Cantidad)[] reposicion = [(film, 10), (tinta, 250), (polvo, 150)];
        var compra = Agregar(new Compra
        {
            Fecha = ahora.AddDays(-130),
            Comprobante = "DTF1-000016",
            ProveedorId = proveedores[5].Id,
            NombreProveedor = proveedores[5].RazonSocial,
            Condicion = CondicionCompra.Contado,
            CuentaId = _cuentas[0].Id,
            Total = reposicion.Sum(x => x.Material.Costo * x.Cantidad)
        });
        foreach (var (material, cantidad) in reposicion)
            Agregar(new CompraDetalle
            {
                CompraId = compra.Id,
                Tipo = TipoLineaCompra.MateriaPrima,
                NombreArticulo = material.Nombre,
                MateriaPrimaId = material.Id,
                Cantidad = cantidad,
                CostoUnitario = material.Costo,
                Total = cantidad * material.Costo
            });
        _agenda.Add((compra.Fecha, () =>
        {
            foreach (var (material, cantidad) in reposicion)
                MoverStock(material, cantidad, TipoMovimientoInventario.EntradaCompra, compra.Fecha, compra);
            RegistrarCaja(_cuentas[0], compra.Fecha, TipoMovimiento.Egreso, compra.Total, compra.Comprobante, compra, _rubros[1]);
        }
        ));

        for (var i = 0; i < 4; i++)
        {
            var producto = productos[11 + i];
            var prenda = i < 2 ? polo : polera;
            var receta = Agregar(new Receta
            {
                Nombre = $"Estampado {producto.Nombre}",
                ProductoId = producto.Id,
                Rendimiento = 10,
                ManoObra = 40,
                CostosIndirectos = 15
            });
            (MateriaPrima Material, int Cantidad)[] insumos = [(prenda, 10), (film, 3), (tinta, 100), (polvo, 100)];
            foreach (var (material, cantidad) in insumos)
                Agregar(new RecetaInsumo { RecetaId = receta.Id, MateriaPrimaId = material.Id, Cantidad = cantidad });

            var fecha = ahora.AddDays(-120 + i * 15);
            var terminado = fecha.AddHours(3);
            var lote = Agregar(new LoteProduccion
            {
                RecetaId = receta.Id,
                ProductoId = producto.Id,
                NombreReceta = receta.Nombre,
                NombreProducto = producto.Nombre,
                CostoMateriales = insumos.Sum(x => x.Material.Costo * x.Cantidad),
                ManoObra = receta.ManoObra,
                CostosIndirectos = receta.CostosIndirectos,
                NumeroLotes = 1,
                UnidadesPlanificadas = 10,
                UnidadesObtenidas = i == 2 ? 9 : 10,
                Desperdicio = i == 2 ? 1 : 0,
                Motivo = i == 2 ? "Falla de adherencia" : null,
                Responsable = "Jesús Rivera",
                Fecha = fecha,
                TerminadoEn = terminado,
                Situacion = EstadoLote.Terminado,
                CostoTotal = receta.ManoObra + receta.CostosIndirectos + insumos.Sum(x => x.Material.Costo * x.Cantidad)
            });
            _agenda.Add((fecha, () =>
            {
                foreach (var (material, cantidad) in insumos)
                    MoverStock(material, -cantidad, TipoMovimientoInventario.ConsumoProduccion, fecha, lote);
            }
            ));
            _agenda.Add((terminado, () => MoverStock(producto, lote.UnidadesObtenidas,
                TipoMovimientoInventario.EntradaProduccion, terminado, lote)));
        }
    }
}
