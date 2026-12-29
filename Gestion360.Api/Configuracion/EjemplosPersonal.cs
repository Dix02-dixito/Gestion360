using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace Gestion360.Api.Configuracion;

internal static class EjemplosPersonal
{
    private const string Cuenta = "ba3638d4-4203-4bfe-908b-346be86c1202";
    private const string Categoria = "04503661-abf3-465d-8d5b-f8629cc34f1d";
    private const string Cafe = "8e72f93a-d7c5-4c06-a46d-2aec67c8e15c";
    private const string Version = "AAAAAAAAB9E=";
    private const string Fecha = "2026-09-07T15:00:00Z";

    public static void Aplicar(OpenApiOperation op)
    {
        if (op.OperationId == null || op.Responses == null || !op.Responses.TryGetValue("200", out var respuesta) ||
            respuesta.Content == null || !respuesta.Content.TryGetValue("application/json", out var salida)) return;

        void Ejemplo(object? solicitud, object resultado)
        {
            if (solicitud != null && op.RequestBody?.Content?.TryGetValue("application/json", out var entrada) == true)
                entrada.Example = JsonSerializer.SerializeToNode(solicitud);
            salida.Example = JsonSerializer.SerializeToNode(resultado);
        }

        void Ficha(string id, object datos, object? calculados = null)
        {
            var solicitud = JsonSerializer.SerializeToNode(datos)!.AsObject();
            var ficha = solicitud.DeepClone().AsObject();
            ficha["id"] = id;
            ficha["estado"] = "Activo";
            ficha["rowVersion"] = Version;
            if (calculados != null)
                foreach (var (nombre, valor) in JsonSerializer.SerializeToNode(calculados)!.AsObject())
                    ficha[nombre] = valor?.DeepClone();
            if (op.OperationId.EndsWith("_Actualizar", StringComparison.Ordinal))
                solicitud["rowVersion"] = "AAAAAAAAB9A=";
            if (op.OperationId.EndsWith("_Listar", StringComparison.Ordinal))
                Ejemplo(null, new { items = new[] { ficha }, page = 1, pageSize = 10, totalItems = 1, totalPages = 1 });
            else Ejemplo(solicitud, ficha);
        }

        switch (op.OperationId)
        {
            case "Personal_Simular":
                Ejemplo(new
                {
                    anio = 2026,
                    mes = 9,
                    meta = 300,
                    horizonteMeses = 2,
                    reduccionGeneral = 10,
                    reducciones = new[] { new { gastoHormigaId = Cafe, porcentaje = 50 } }
                }, new
                {
                    meta = 300,
                    horizonteMeses = 2,
                    ahorroActual = 100,
                    ahorroMensual = 60,
                    ahorroAnual = 720,
                    ahorroMensualCombinado = 160,
                    mesesParaMeta = 5,
                    mesesConAhorroActual = 2,
                    porGasto = new[] { new { gastoHormigaId = Cafe, descripcion = "Café", costoMensual = 120,
                        porcentaje = 50, ahorroMensual = 60, ahorroAnual = 720 } },
                    serie = new[] { new { mes = 1, acumulado = 60, acumuladoConAhorroActual = 160 },
                        new { mes = 2, acumulado = 120, acumuladoConAhorroActual = 320 } }
                });
                return;
            case "Presupuestos_Copiar":
                Ejemplo(new { anio = 2026, mes = 12, sobrescribir = false }, new { anio = 2027, mes = 1, copiados = 6, omitidos = 1 });
                return;
            case "Presupuestos_Guardar":
            case "Presupuestos_Listar":
                var fila = new
                {
                    categoriaId = Categoria,
                    categoria = "Comida",
                    icono = "restaurant",
                    anio = 2026,
                    mes = 9,
                    presupuesto = 500,
                    gastado = 425,
                    disponible = 75,
                    porcentaje = 85,
                    alerta = "Advertencia",
                    disponiblePorDia = 7.50m,
                    rowVersion = Version
                };
                if (op.OperationId == "Presupuestos_Guardar") Ejemplo(new { anio = 2026, mes = 9, monto = 500 }, fila);
                else Ejemplo(null, new
                {
                    items = new[] { fila },
                    page = 1,
                    pageSize = 10,
                    totalItems = 1,
                    totalPages = 1,
                    anio = 2026,
                    mes = 9,
                    presupuesto = 500,
                    gastado = 425,
                    sinPresupuestar = 0,
                    disponible = 75,
                    disponiblePorDia = 7.50m,
                    diasRestantes = 10
                });
                return;
            case "GastosHormiga_Analisis":
                Ejemplo(null, new
                {
                    anio = 2026,
                    mes = 9,
                    totalMensual = 120,
                    totalAnual = 1440,
                    gastos = 800,
                    porcentajeSobreGastos = 15,
                    mayorPeso = new
                    {
                        id = Cafe,
                        descripcion = "Café",
                        costoUnitario = 8,
                        vecesAlMes = 15,
                        totalMensual = 120,
                        totalAnual = 1440,
                        anio = 2026,
                        mes = 9,
                        categoriaId = Categoria,
                        estado = "Activo",
                        rowVersion = Version
                    },
                    mesAnterior = 100,
                    variacion = 20,
                    variacionPorcentaje = 20
                });
                return;
        }

        switch (op.OperationId.Split('_')[0])
        {
            case "CategoriasPersonales":
                Ficha(Categoria, new { nombre = "Comida", tipo = "Gasto", icono = "restaurant" });
                break;
            case "IngresosPersonales":
                Ficha("ce7531f6-9397-4654-a267-507b59aa6aad",
                    new
                    {
                        nombre = "Sueldo",
                        tipo = "Fijo",
                        monto = 3200,
                        cuentaId = Cuenta,
                        fecha = Fecha,
                        frecuencia = "Mensual",
                        diaCobro = 7
                    }, new { proximaEjecucion = "2026-10-07T15:00:00Z" });
                break;
            case "GastosPersonales":
                Ficha("c0ce698f-b7ad-4332-a439-5e05059ae47e",
                    new
                    {
                        descripcion = "Almuerzo",
                        tipo = "Variable",
                        monto = 20,
                        cuentaId = Cuenta,
                        categoriaId = Categoria,
                        fecha = Fecha,
                        frecuencia = "Unica"
                    });
                break;
            case "GastosHormiga":
                Ficha(Cafe, new { descripcion = "Café", costoUnitario = 8, vecesAlMes = 15, anio = 2026, mes = 9, categoriaId = Categoria },
                    new { totalMensual = 120, totalAnual = 1440 });
                break;
            case "Recordatorios":
                Ficha("c0299ffc-b091-4973-a740-c1cd0f348350", new
                {
                    titulo = "Renovar seguro",
                    fecha = Fecha,
                    monto = 120,
                    frecuencia = "Unica",
                    completado = false
                });
                break;
            case "Metas":
                Ficha("ca6b6fe6-3700-4a09-b5b9-b509766beaa9", new { nombre = "Fondo de emergencia", monto = 300, horizonteMeses = 2 },
                    new { fecha = Fecha, ahorroMensualObjetivo = 150 });
                break;
        }
    }
}
