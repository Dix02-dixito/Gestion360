using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Gestion360.Domain;
using static Gestion360.Tests.ComercioTests;
using static Gestion360.Tests.CuentasTests;

namespace Gestion360.Tests;

public sealed class AhorroTests
{
    [Fact]
    public void Presupuesto_AvisaDesdeEl85PorCientoYLimitaElGastoDiario()
    {
        AvancePresupuesto.Calcular(100, 84.99m, 3).Should().Be(new AvancePresupuesto(15.01m, 84.99m, AlertaPresupuesto.Normal, 5));
        AvancePresupuesto.Calcular(100, 85, 3).Alerta.Should().Be(AlertaPresupuesto.Advertencia);
        AvancePresupuesto.Calcular(100, 100, 3).Alerta.Should().Be(AlertaPresupuesto.Agotado);
        AvancePresupuesto.Calcular(100, 123, 3).Should().Be(new AvancePresupuesto(-23, 123, AlertaPresupuesto.Excedido, 0));
        AvancePresupuesto.Calcular(null, 40, 3).Alerta.Should().Be(AlertaPresupuesto.SinPresupuesto);
        AvancePresupuesto.Calcular(0, 10, 3).Porcentaje.Should().BeNull();
        AvancePresupuesto.Calcular(50, 0, 0).DisponiblePorDia.Should().Be(0);
    }

    [Fact]
    public void Simulador_RedondeaCentimosYMesesCompletosSinDividirEntreCero()
    {
        PlanAhorro.Reducir(3.35m, 1, 50).Should().Be(1.68m);
        PlanAhorro.Meses(100, 30).Should().Be(4);
        PlanAhorro.Meses(100, 0).Should().BeNull();
        PlanAhorro.Meses(100, -10).Should().BeNull();
        Action porcentaje = () => PlanAhorro.Reducir(1, 2, 101);
        porcentaje.Should().Throw<ArgumentOutOfRangeException>();
    }

    private static async Task<Guid> Categoria(HttpClient http) =>
        (await Leer(await http.PostAsJsonAsync("personal/categorias", new { nombre = "Paseos", tipo = "Gasto" })))["id"]!.GetValue<Guid>();

    [Fact]
    public async Task Presupuesto_DetectaGastoEnLimaVersionObsoletaYCopiaSinSobrescribir()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var cuentaId = (await Abrir(http, "Personal", 200))["id"]!.GetValue<Guid>();
        var categoriaId = await Categoria(http);
        var ruta = $"personal/presupuestos/{categoriaId}";
        var presupuesto = await Leer(await http.PutAsJsonAsync(ruta, new { anio = 2024, mes = 12, monto = 90 }));
        var editar = new { anio = 2024, mes = 12, monto = 100, rowVersion = presupuesto["rowVersion"]!.ToString() };
        await Leer(await http.PutAsJsonAsync(ruta, editar));
        (await http.PutAsJsonAsync(ruta, editar)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var gasto = await Leer(await http.PostAsJsonAsync("personal/gastos", new
        { descripcion = "Celebración", tipo = "Variable", monto = 85, categoriaId, cuentaId, fecha = "2024-12-31T23:30:00-05:00" }));
        var filtro = $"personal/presupuestos?anio=2024&mes=12&categoriaId={categoriaId}";
        var respuesta = await Leer(await http.GetAsync(filtro + "&alerta=Advertencia"));
        respuesta["totalItems"]!.GetValue<int>().Should().Be(1);
        respuesta["items"]![0]!["porcentaje"]!.GetValue<decimal>().Should().Be(85);
        respuesta["disponible"]!.GetValue<decimal>().Should().Be(15);
        respuesta["disponiblePorDia"]!.GetValue<decimal>().Should().Be(0);
        (await http.DeleteAsync($"personal/gastos/{gasto["id"]}")).EnsureSuccessStatusCode();
        (await Leer(await http.GetAsync(filtro)))["gastado"]!.GetValue<decimal>().Should().Be(0);
        async Task<JsonObject> Copiar(bool sobrescribir = false) =>
            await Leer(await http.PostAsJsonAsync("personal/presupuestos/copiar", new { anio = 2024, mes = 12, sobrescribir }));
        var resultado = await Copiar();
        resultado["anio"]!.GetValue<int>().Should().Be(2025);
        resultado["mes"]!.GetValue<int>().Should().Be(1);
        resultado["copiados"]!.GetValue<int>().Should().Be(1);
        var destino = $"personal/presupuestos?anio=2025&mes=1&categoriaId={categoriaId}";
        var fila = (await Leer(await http.GetAsync(destino)))["items"]![0]!;
        await Leer(await http.PutAsJsonAsync(ruta, new { anio = 2025, mes = 1, monto = 80, rowVersion = fila["rowVersion"]!.ToString() }));
        (await Copiar())["omitidos"]!.GetValue<int>().Should().Be(1);
        (await Leer(await http.GetAsync(destino)))["presupuesto"]!.GetValue<decimal>().Should().Be(80);
        (await Copiar(true))["copiados"]!.GetValue<int>().Should().Be(1);
        (await Leer(await http.GetAsync(destino)))["presupuesto"]!.GetValue<decimal>().Should().Be(100);
    }

    [Fact]
    public async Task Hormiga_AnalizaMesAnteriorSinDuplicarGastosYProyectaConDeficit()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var cuentaId = (await Abrir(http, "Personal", 150))["id"]!.GetValue<Guid>();
        var categoriaId = await Categoria(http);
        await Leer(await http.PostAsJsonAsync("personal/gastos", new
        { descripcion = "Consumo", tipo = "Variable", monto = 100, categoriaId, cuentaId, fecha = "2024-02-29T15:00:00-05:00" }));
        const string ruta = "personal/gastos-hormiga";
        async Task<JsonObject> Crear(string descripcion, int mes, int costoUnitario) =>
            await Leer(await http.PostAsJsonAsync(ruta, new { descripcion, costoUnitario, vecesAlMes = 5, mes, anio = 2024, categoriaId }));
        var enero = await Crear("Café", 1, 8);
        var cafe = await Crear("Café", 2, 6);
        await Crear("Galletas", 2, 4);
        var id = cafe["id"]!.GetValue<Guid>();
        var detalle = $"{ruta}/{id}";
        cafe["costoUnitario"] = 8;
        await Leer(await http.PutAsJsonAsync(detalle, cafe));
        (await http.PutAsJsonAsync(detalle, cafe)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        const string analisis = ruta + "/analisis?anio=2024&mes=2";
        var datos = await Leer(await http.GetAsync(analisis));
        datos["totalMensual"]!.GetValue<decimal>().Should().Be(60);
        datos["totalAnual"]!.GetValue<decimal>().Should().Be(720);
        datos["mayorPeso"]!["id"]!.GetValue<Guid>().Should().Be(id);
        datos["porcentajeSobreGastos"]!.GetValue<decimal>().Should().Be(60);
        datos["variacion"]!.GetValue<decimal>().Should().Be(20);
        datos["variacionPorcentaje"]!.GetValue<decimal>().Should().Be(50);
        (await http.DeleteAsync(detalle)).EnsureSuccessStatusCode();
        (await Leer(await http.GetAsync(analisis)))["totalMensual"]!.GetValue<decimal>().Should().Be(20);
        (await http.PatchAsync(detalle + "/restaurar", null)).EnsureSuccessStatusCode();
        (await Leer(await http.GetAsync(detalle)))["totalMensual"]!.GetValue<decimal>().Should().Be(40);
        Task<HttpResponseMessage> Simular(params object[] reducciones) => http.PostAsJsonAsync("personal/simulador",
            new { anio = 2024, mes = 2, meta = 101, horizonteMeses = 6, reduccionGeneral = 25, reducciones });
        var opcion = new { gastoHormigaId = id, porcentaje = 50 };
        var s = await Leer(await Simular(opcion));
        s["ahorroActual"]!.GetValue<decimal>().Should().Be(-100);
        s["ahorroMensual"]!.GetValue<decimal>().Should().Be(25);
        s["ahorroAnual"]!.GetValue<decimal>().Should().Be(300);
        s["mesesParaMeta"]!.GetValue<decimal>().Should().Be(5);
        s["mesesConAhorroActual"].Should().BeNull();
        s["serie"]![5]!["acumulado"]!.GetValue<decimal>().Should().Be(150);
        s["serie"]![5]!["acumuladoConAhorroActual"]!.GetValue<decimal>().Should().Be(-450);
        (await Simular(opcion, opcion)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Simular(new { gastoHormigaId = enero["id"], porcentaje = 10 })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Simular(new { gastoHormigaId = id, porcentaje = -1 })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await http.PostAsJsonAsync("personal/simulador", new { meta = 0, horizonteMeses = 1201 })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Leer(await http.GetAsync($"cuentas/{cuentaId}")))["saldo"]!.GetValue<decimal>().Should().Be(50);
    }

    [Fact]
    public async Task Meta_CalculaCuotaRedondeandoHaciaArribaYRespetaElArchivado()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var meta = await Leer(await http.PostAsJsonAsync("personal/metas", new { nombre = "Licencia", monto = 100, horizonteMeses = 3 }));
        meta["ahorroMensualObjetivo"]!.GetValue<decimal>().Should().Be(33.34m);
        var ruta = $"personal/metas/{meta["id"]}";
        async Task<string?> MetaActiva() => (await Leer(await http.GetAsync("personal/dashboard")))["meta"]?["nombre"]?.ToString();
        (await MetaActiva()).Should().Be("Licencia");
        (await http.PatchAsync(ruta + "/archivar", null)).EnsureSuccessStatusCode();
        (await MetaActiva()).Should().NotBe("Licencia");
        (await http.PatchAsync(ruta + "/restaurar", null)).EnsureSuccessStatusCode();
        (await MetaActiva()).Should().Be("Licencia");
    }
}
