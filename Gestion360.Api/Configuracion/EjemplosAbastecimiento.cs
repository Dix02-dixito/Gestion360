using System.Text.Json;
using Microsoft.OpenApi;

namespace Gestion360.Api.Configuracion;

internal static class EjemplosAbastecimiento
{
    private const string Proveedor = "001c74e8-29ed-4b66-9479-c8e566a05a01";
    private const string Materia = "001c74e8-29ed-4b66-9479-c8e566a05a02";
    private const string Producto = "001c74e8-29ed-4b66-9479-c8e566a05a03";
    private const string Compra = "001c74e8-29ed-4b66-9479-c8e566a05a04";
    private const string Deuda = "001c74e8-29ed-4b66-9479-c8e566a05a05";
    private const string Cuenta = "001c74e8-29ed-4b66-9479-c8e566a05a06";
    private const string Receta = "001c74e8-29ed-4b66-9479-c8e566a05a07";
    private const string Lote = "001c74e8-29ed-4b66-9479-c8e566a05a08";
    private const string Version = "AAAAAAAAB9E=";
    private const string Fecha = "2026-09-07T15:00:00Z";

    public static void Aplicar(OpenApiOperation op)
    {
        void Ejemplo(object? solicitud, object respuesta)
        {
            if (solicitud != null && op.RequestBody?.Content?.TryGetValue("application/json", out var entrada) == true)
                entrada.Example = JsonSerializer.SerializeToNode(solicitud);
            if (op.Responses?["200"].Content?.TryGetValue("application/json", out var salida) == true)
                salida.Example = JsonSerializer.SerializeToNode(respuesta);
        }

        switch (op.OperationId)
        {
            case "Proveedores_Crear":
                Ejemplo(new { razonSocial = "DTF Lima", ruc = "20607891236" },
                    new { id = Proveedor, razonSocial = "DTF Lima", ruc = "20607891236", deuda = 0, estado = "Activo", rowVersion = Version });
                break;
            case "MateriasPrimas_Crear":
                Ejemplo(new { nombre = "Film DTF", unidad = "m", costo = 10, stock = 50, stockMinimo = 5, proveedorId = Proveedor },
                    new
                    {
                        id = Materia,
                        nombre = "Film DTF",
                        unidad = "m",
                        costo = 10,
                        stock = 50,
                        stockMinimo = 5,
                        proveedorId = Proveedor,
                        proveedor = "DTF Lima",
                        estado = "Activo",
                        rowVersion = Version
                    });
                break;
            case "Compras_Crear":
                Ejemplo(new
                {
                    proveedorId = Proveedor,
                    comprobante = "F001-123",
                    fecha = Fecha,
                    condicion = "Credito15",
                    items = new[] { new { tipo = "MateriaPrima", materiaPrimaId = Materia, cantidad = 5.5m, costoUnitario = 10 } }
                },
                    new
                    {
                        id = Compra,
                        proveedorId = Proveedor,
                        proveedor = "DTF Lima",
                        comprobante = "F001-123",
                        fecha = Fecha,
                        condicion = "Credito15",
                        total = 55,
                        estado = "Registrada",
                        cuentaPorPagarId = Deuda,
                        vencimiento = "2026-09-22T15:00:00Z",
                        saldoPendiente = 55,
                        pagos = Array.Empty<object>(),
                        items = new[] { new { tipo = "MateriaPrima", materiaPrimaId = Materia, nombre = "Film DTF",
                            cantidad = 5.5m, costoUnitario = 10, total = 55 } },
                        rowVersion = Version
                    });
                break;
            case "PagosProveedor_Registrar":
                Ejemplo(new { cuentaPorPagarId = Deuda, cuentaId = Cuenta, monto = 25 },
                    new { id = "001c74e8-29ed-4b66-9479-c8e566a05a09", cuentaPorPagarId = Deuda, cuentaId = Cuenta, fecha = Fecha, monto = 25 });
                break;
            case "Recetas_Crear":
                Ejemplo(new
                {
                    nombre = "Estampado",
                    productoId = Producto,
                    rendimiento = 10,
                    manoObra = 30,
                    costosIndirectos = 5,
                    insumos = new[] { new { materiaPrimaId = Materia, cantidad = 2.5m } }
                },
                    new
                    {
                        id = Receta,
                        nombre = "Estampado",
                        productoId = Producto,
                        producto = "Polo DTF",
                        rendimiento = 10,
                        manoObra = 30,
                        costosIndirectos = 5,
                        estado = "Activo",
                        rowVersion = Version,
                        insumos = new[] { new { materiaPrimaId = Materia, nombre = "Film DTF", unidad = "m", cantidad = 2.5m, costoUnitario = 10, importe = 25 } }
                    });
                break;
            case "Recetas_SimularPrecio":
                Ejemplo(null, new { precio = 20, costoUnitario = 6, margen = 70, gananciaUnidad = 14, gananciaLote = 140 });
                break;
            case "Lotes_Crear":
            case "Lotes_Terminar":
                bool cerrar = op.OperationId == "Lotes_Terminar";
                Ejemplo(cerrar ? new { unidadesObtenidas = 9, desperdicio = 1, motivo = "Falla de impresión", rowVersion = Version }
                        : new { recetaId = Receta, numeroLotes = 1, responsable = "Ana Torres", fecha = Fecha },
                    new
                    {
                        id = Lote,
                        recetaId = Receta,
                        receta = "Estampado",
                        productoId = Producto,
                        producto = "Polo DTF",
                        numeroLotes = 1,
                        responsable = "Ana Torres",
                        fecha = Fecha,
                        unidadesPlanificadas = 10,
                        unidadesObtenidas = cerrar ? 9 : 0,
                        desperdicio = cerrar ? 1 : 0,
                        motivo = cerrar ? "Falla de impresión" : null,
                        terminadoEn = cerrar ? "2026-09-07T19:00:00Z" : null,
                        rendimientoPorcentaje = cerrar ? 90 : 0,
                        costoTotal = 60,
                        costoMateriales = 25,
                        manoObra = 30,
                        costosIndirectos = 5,
                        costoUnitarioReal = cerrar ? 6.67m : (decimal?)null,
                        estado = cerrar ? "Terminado" : "EnProceso",
                        rowVersion = cerrar ? "AAAAAAAAB9I=" : Version,
                        consumos = new[] { new { materiaPrimaId = Materia, nombre = "Film DTF", unidad = "m", cantidad = 2.5m, costoUnitario = 10 } }
                    });
                break;
        }
    }
}
