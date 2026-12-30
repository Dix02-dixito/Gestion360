using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ClosedXML.Excel;
using FluentAssertions;
using Gestion360.Application.Acceso;
using Gestion360.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using static Gestion360.Tests.ComercioTests;

namespace Gestion360.Tests;

public sealed class MultiusuarioTests
{
    [Fact]
    public async Task MismaRed_UnBloqueoNoImpideEntrarAOtraPersona()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar(conEjemplos: false);
        await using var scope = api.Services.CreateAsyncScope();
        var administradores = scope.ServiceProvider.GetRequiredService<Administradores>();
        await administradores.Crear("Ana", "ana@example.test", "Temporal123", default);
        await administradores.Crear("Luis", "luis@example.test", "Temporal456", default);
        for (var i = 1; i <= 5; i++)
        {
            var respuesta = await http.PostAsJsonAsync("auth/login", new { correo = "ana@example.test", password = "incorrecta" });
            respuesta.StatusCode.Should().Be(i == 5 ? HttpStatusCode.Locked : HttpStatusCode.Unauthorized);
        }
        var bloqueada = await http.PostAsJsonAsync("auth/login", new { correo = "ANA@example.test", password = "Temporal123" });
        bloqueada.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        bloqueada.Headers.RetryAfter.Should().NotBeNull();
        (await http.PostAsJsonAsync("auth/login", new { correo = "luis@example.test", password = "Temporal456" }))
            .EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task UsoPersonal_SinNegocioNiRucPermiteRegistrarIngresos()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar(conEjemplos: false);
        await using var scope = api.Services.CreateAsyncScope();
        var gestion = scope.ServiceProvider.GetRequiredService<Administradores>();
        var correo = "personal@example.test";
        var password = Guid.NewGuid().ToString("N") + "B2";
        await gestion.Crear("Luisa", correo, password, default);
        var sesion = await Leer(await http.PostAsJsonAsync("auth/login", new { correo, password }));
        http.DefaultRequestHeaders.Authorization = new("Bearer", sesion["accessToken"]!.ToString());
        var perfil = await http.GetAsync("perfil");
        (perfil.Headers.CacheControl?.NoStore).Should().BeTrue();
        var datos = await Leer(perfil);
        await Leer(await http.PutAsJsonAsync("perfil/preferencias", new
        {
            espacioInicial = "Personal", rowVersion = datos["preferencias"]!["rowVersion"]
        }));
        var cuenta = await CuentasTests.Abrir(http, "Personal", 0);
        await Leer(await http.PostAsJsonAsync("personal/ingresos", new
        {
            nombre = "Diseño", monto = 120, tipo = "Variable", frecuencia = "PorProyecto", cuentaId = cuenta["id"]
        }));
        await VerificarSaldo(http, 0, 120);
        (await http.GetAsync("negocio")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Leer(await http.GetAsync("perfil")))["preferencias"]!["espacioInicial"]!.ToString().Should().Be("Personal");
        (await http.GetAsync("personal/dashboard")).EnsureSuccessStatusCode();
        (await http.GetAsync("personal/reportes")).EnsureSuccessStatusCode();
        (await http.GetAsync("perfil/backup")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task DosAdministradores_AislanNegociosGastosVentasSaldosYExportaciones()
    {
        await using var api = new ApiPruebas();
        using var inicial = await api.Preparar(conEjemplos: false);
        await ComprobarAislamiento(api);
    }

    internal static async Task ComprobarAislamiento(WebApplicationFactory<Program> api)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var administradores = scope.ServiceProvider.GetRequiredService<Administradores>();
        HttpClient Cliente() => api.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://localhost/api/v1/")
        });
        using var ana = Cliente();
        using var luis = Cliente();
        var a = await Configurar(ana, administradores, "Ana");
        var b = await Configurar(luis, administradores, "Luis");
        a.Producto.Should().NotBe(b.Producto);
        var venta = await Leer(await ana.PostAsJsonAsync("ventas", new
        {
            items = new[] { new { productoId = a.Producto, cantidad = 2 } },
            metodo = "Efectivo", cuentaId = a.Caja, montoRecibido = 50, descuento = 0.50m
        }));
        venta["total"]!.GetValue<decimal>().Should().Be(39.50m);
        var idVenta = venta["id"]!.GetValue<Guid>();
        var gasto = await Leer(await ana.PostAsJsonAsync("personal/gastos", new
        {
            descripcion = "Comida de Ana", tipo = "Variable", cuentaId = a.Personal,
            categoriaId = a.CategoriaPersonal, monto = 12.30m
        }));
        var retiro = await Leer(await ana.PostAsJsonAsync("transferencias", new
        {
            cuentaOrigenId = a.Caja, cuentaDestinoId = a.Personal, monto = 30, concepto = "Retiro de Ana"
        }));
        foreach (var ruta in new[]
        {
            $"productos/{a.Producto}", $"cuentas/{a.Caja}", $"cuentas/{a.Personal}/movimientos",
            $"ventas/{idVenta}", $"ventas/{idVenta}/comprobante", $"personal/gastos/{gasto["id"]}",
            $"transferencias/{retiro["id"]}"
        })
            (await luis.GetAsync(ruta)).StatusCode.Should().Be(HttpStatusCode.NotFound, ruta);
        (await luis.PatchAsync($"productos/{a.Producto}/archivar", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await luis.PostAsync($"ventas/{idVenta}/anular", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await luis.DeleteAsync($"personal/gastos/{gasto["id"]}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var transferencia = await luis.PostAsJsonAsync("transferencias", new
        {
            cuentaOrigenId = b.Caja, cuentaDestinoId = a.Personal, monto = 1, concepto = "Entre titulares"
        });
        transferencia.StatusCode.Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.NotFound);
        foreach (var ruta in new[] { "ventas", "transferencias", "personal/gastos", "caja/movimientos" })
            (await Leer(await luis.GetAsync(ruta)))["totalItems"]!.GetValue<int>().Should().Be(0, ruta);

        await VerificarSaldo(ana, 109.50m, 67.70m);
        await VerificarSaldo(luis, 100m, 50m);
        (await Leer(await ana.GetAsync("productos")))["items"]![0]!["stock"]!.GetValue<decimal>().Should().Be(3);
        (await Leer(await luis.GetAsync("productos")))["items"]![0]!["stock"]!.GetValue<decimal>().Should().Be(5);
        (await luis.GetStringAsync("productos/exportar?formato=csv")).Should().Contain("Producto Luis").And.NotContain("Producto Ana");
        using var archivo = await luis.GetStreamAsync("perfil/backup");
        using var libro = new XLWorkbook(archivo);
        var celdas = libro.Worksheets.SelectMany(h => h.CellsUsed()).Where(c => c.DataType == XLDataType.Text)
            .Select(c => c.GetString()).ToList();
        celdas.Should().Contain("Producto Luis").And.NotContain("Producto Ana").And.NotContain("Comida de Ana");

        (await ana.PostAsync($"ventas/{idVenta}/anular", null)).EnsureSuccessStatusCode();
        await VerificarSaldo(ana, 70m, 67.70m);
        (await ana.PostAsJsonAsync("auth/logout", new { a.Sesion.RefreshToken })).EnsureSuccessStatusCode();
        (await ana.GetAsync("perfil")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var renovada = await luis.PostAsJsonAsync("auth/refresh", new { b.Sesion.RefreshToken });
        renovada.EnsureSuccessStatusCode();
        var sesion = await renovada.Content.ReadFromJsonAsync<SesionDto>();
        luis.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);
        (await Leer(await luis.GetAsync("perfil")))["nombre"]!.ToString().Should().Be("Luis");
        await VerificarSaldo(luis, 100m, 50m);
    }

    private static async Task VerificarSaldo(HttpClient http, decimal caja, decimal personal)
    {
        var resumen = await Leer(await http.GetAsync("cuentas/resumen"));
        resumen["negocio"]!.GetValue<decimal>().Should().Be(caja);
        resumen["personal"]!.GetValue<decimal>().Should().Be(personal);
        resumen["patrimonioTotal"]!.GetValue<decimal>().Should().Be(caja + personal);
    }

    private sealed record Titular(SesionDto Sesion, Guid Caja, Guid Personal, Guid Producto, Guid CategoriaPersonal);

    private static async Task<Titular> Configurar(HttpClient http, Administradores administradores, string nombre)
    {
        var correo = $"{nombre}@example.test";
        var password = Guid.NewGuid().ToString("N") + "A5";
        await administradores.Crear(nombre, correo, password, default);
        var respuesta = await http.PostAsJsonAsync("auth/login", new { correo, password });
        respuesta.EnsureSuccessStatusCode();
        var sesion = await respuesta.Content.ReadFromJsonAsync<SesionDto>();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);
        (await Leer(await http.GetAsync("negocio/setup-status")))["pasoCompletado"]!.GetValue<int>().Should().Be(0);
        await VerificarSaldo(http, 0, 0);
        for (int paso = 1; paso <= 3; paso++)
        {
            var estado = await Leer(await http.GetAsync("negocio/setup-status"));
            (await http.PutAsJsonAsync("negocio", new
            {
                nombre = "Tienda " + nombre, pasoCompletado = paso, rowVersion = estado["rowVersion"]
            })).EnsureSuccessStatusCode();
        }
        foreach (var razonSocial in new[] { "Taller", "Distribuidor" })
            (await http.PostAsJsonAsync("proveedores", new { razonSocial })).EnsureSuccessStatusCode();
        var caja = await CuentasTests.Abrir(http, "Negocio", 100);
        var personal = await CuentasTests.Abrir(http, "Personal", 50);
        var categoria = await Leer(await http.PostAsJsonAsync("categorias", new { nombre = "Ropa", color = "#006D5F" }));
        var producto = await Leer(await http.PostAsJsonAsync("productos", new
        {
            nombre = "Producto " + nombre, sku = "POLO-01", categoriaId = categoria["id"],
            costo = 10, precio = 20, stockInicial = 5, stockMinimo = 1
        }));
        var comida = await Leer(await http.PostAsJsonAsync("personal/categorias", new { nombre = "Comida", tipo = "Gasto", icono = "utensils" }));
        return new Titular(sesion, caja["id"]!.GetValue<Guid>(), personal["id"]!.GetValue<Guid>(),
            producto["id"]!.GetValue<Guid>(), comida["id"]!.GetValue<Guid>());
    }
}
