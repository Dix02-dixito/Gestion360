using System.Text.Json;
using Microsoft.OpenApi;

namespace Gestion360.Api.Configuracion;

internal static class EjemplosFinanzas
{
    private const string Cuenta = "ba3638d4-4203-4bfe-908b-346be86c1201";
    private const string Personal = "ba3638d4-4203-4bfe-908b-346be86c1202";
    private const string Rubro = "ba3638d4-4203-4bfe-908b-346be86c1203";
    private const string Asiento = "ba3638d4-4203-4bfe-908b-346be86c1204";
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
            case "Cuentas_Crear":
                Ejemplo(new { nombre = "Caja ferias", espacio = "Negocio", tipo = "Efectivo", saldoInicial = 150 },
                    new
                    {
                        id = Cuenta,
                        nombre = "Caja ferias",
                        espacio = "Negocio",
                        tipo = "Efectivo",
                        saldoInicial = 150,
                        saldo = 150,
                        estado = "Activo",
                        rowVersion = Version
                    });
                break;
            case "Cuentas_Resumen":
                Ejemplo(null, new { patrimonioTotal = 2450, negocio = 150, personal = 2300, numeroCuentas = 2 });
                break;
            case "CategoriasFinancieras_Crear":
                Ejemplo(new { nombre = "Servicio de montaje", tipo = "Ingreso" },
                    new
                    {
                        id = Rubro,
                        nombre = "Servicio de montaje",
                        tipo = "Ingreso",
                        acumuladoMes = 0,
                        participacionPorcentaje = 0,
                        estado = "Activo",
                        rowVersion = Version
                    });
                break;
            case "Finanzas_Registrar":
                Ejemplo(new
                {
                    tipo = "Ingreso",
                    cuentaId = Cuenta,
                    categoriaId = Rubro,
                    descripcion = "Montaje de equipos",
                    monto = 250,
                    fecha = Fecha,
                    recurrente = true
                },
                    new
                    {
                        id = Asiento,
                        tipo = "Ingreso",
                        cuentaId = Cuenta,
                        cuenta = "Caja ferias",
                        espacio = "Negocio",
                        categoriaId = Rubro,
                        categoria = "Servicio de montaje",
                        origen = "Manual",
                        descripcion = "Montaje de equipos",
                        monto = 250,
                        fecha = Fecha,
                        saldoResultante = 400,
                        estado = "Vigente",
                        recurrente = true,
                        proximaEjecucion = "2026-10-07T15:00:00Z",
                        rowVersion = Version
                    });
                break;
            case "Caja_Cerrar":
                Ejemplo(new { cuentaId = Cuenta, contado = 399.50m, observacion = "Fin del turno" },
                    new
                    {
                        id = "ba3638d4-4203-4bfe-908b-346be86c1205",
                        cuentaId = Cuenta,
                        cuenta = "Caja ferias",
                        fecha = Fecha,
                        esperado = 400,
                        contado = 399.50m,
                        diferencia = -0.50m,
                        observacion = "Fin del turno",
                        rowVersion = Version
                    });
                break;
            case "Transferencias_Crear":
                Ejemplo(new { cuentaOrigenId = Cuenta, cuentaDestinoId = Personal, monto = 50, concepto = "Ahorro personal" },
                    new
                    {
                        id = "ba3638d4-4203-4bfe-908b-346be86c1206",
                        cuentaOrigenId = Cuenta,
                        cuentaOrigen = "Caja ferias",
                        espacioOrigen = "Negocio",
                        cuentaDestinoId = Personal,
                        cuentaDestino = "Interbank Ahorro",
                        espacioDestino = "Personal",
                        monto = 50,
                        fecha = Fecha,
                        concepto = "Ahorro personal",
                        tipo = "RetiroPropietario",
                        rowVersion = Version
                    });
                break;
            case "Reportes_EstadoResultados":
                Ejemplo(null, new
                {
                    desde = "2026-09-01T05:00:00Z",
                    hastaExclusivo = "2026-10-01T05:00:00Z",
                    ventas = 1180,
                    igvFacturado = 180,
                    devoluciones = 0,
                    ventasNetas = 1180,
                    costoVentas = 700,
                    gananciaBruta = 480,
                    otrosIngresos = 250,
                    gastos = 140,
                    gananciaNeta = 590,
                    margenPorcentaje = 50,
                    gastosPorCategoria = new[] { new { nombre = "Publicidad", monto = 140 } }
                });
                break;
        }
    }
}
