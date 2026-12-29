using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Gestion360.Domain;
using Microsoft.EntityFrameworkCore;
using static Gestion360.Tests.ComercioTests;

namespace Gestion360.Tests;

public sealed class CuentasTests
{
    [Theory]
    [InlineData(Espacio.Negocio, Espacio.Negocio, TipoTransferencia.Interna)]
    [InlineData(Espacio.Personal, Espacio.Personal, TipoTransferencia.Interna)]
    [InlineData(Espacio.Negocio, Espacio.Personal, TipoTransferencia.RetiroPropietario)]
    [InlineData(Espacio.Personal, Espacio.Negocio, TipoTransferencia.AportePropietario)]
    public void Transferencia_ClasificaYConservaPatrimonio(Espacio desde, Espacio hasta, TipoTransferencia esperado)
    {
        var a = new Cuenta { Nombre = "A", Espacio = desde, SaldoInicial = 100 };
        var b = new Cuenta { Nombre = "B", Espacio = hasta, SaldoInicial = 15 };
        var t = Transferencia.Ejecutar(a, b, 25.50m, "Prueba", DateTime.UtcNow);
        t.Tipo.Should().Be(esperado);
        a.Saldo.Should().Be(74.50m);
        b.Saldo.Should().Be(40.50m);
        Assert.Throws<InvalidOperationException>(() => Transferencia.Ejecutar(a, a, 5, "Misma cuenta", DateTime.UtcNow));
        foreach (var monto in new[] { 75m, 0m, -5m, 0.001m })
            Assert.Throws<ArgumentOutOfRangeException>(() => Transferencia.Ejecutar(a, b, monto, "Inválida", DateTime.UtcNow));
        (a.Saldo + b.Saldo).Should().Be(115);
        a.Saldo.Should().Be(74.50m);
    }

    internal static async Task<JsonObject> Abrir(HttpClient http, string espacio, decimal saldo) =>
        await Leer(await http.PostAsJsonAsync("cuentas", new
        { nombre = "Cuenta de control", espacio, tipo = "Efectivo", saldoInicial = saldo }));

    [Fact]
    public async Task Cuenta_ValidaEdicionVersionArchivadoYRestauracion()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var c = await Abrir(http, "Negocio", 0);
        var ruta = $"cuentas/{c["id"]}";
        c["espacio"] = "Personal";
        (await http.PutAsJsonAsync(ruta, c)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        c["espacio"] = "Negocio";
        c["saldoInicial"] = 900;
        (await http.PutAsJsonAsync(ruta, c)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        c["saldoInicial"] = 0;
        c["nombre"] = "Caja auxiliar";
        await Leer(await http.PutAsJsonAsync(ruta, c));
        (await http.PutAsJsonAsync(ruta, c)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await http.DeleteAsync(ruta)).EnsureSuccessStatusCode();
        (await http.GetAsync(ruta)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var archivo = await Leer(await http.GetAsync("cuentas?estado=Archivado&search=auxiliar&tipo=Efectivo&espacio=Negocio"));
        archivo["totalItems"]!.GetValue<int>().Should().Be(1);
        (await http.PatchAsync(ruta + "/restaurar", null)).EnsureSuccessStatusCode();
        (await Leer(await http.GetAsync(ruta)))["estado"]!.ToString().Should().Be("Activo");
        (await http.PatchAsync(ruta + "/archivar", null)).EnsureSuccessStatusCode();
        var conSaldo = await Abrir(http, "Personal", 0.01m);
        (await http.DeleteAsync($"cuentas/{conSaldo["id"]}")).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Retiro_SeReflejaEnAmbasCuentasYSeAnulaEnUnaTransaccion()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var a = await Abrir(http, "Negocio", 100);
        var b = await Abrir(http, "Personal", 0);
        var inicial = await Leer(await http.GetAsync("cuentas/resumen"));
        var datos = new { cuentaOrigenId = a["id"], cuentaDestinoId = b["id"], monto = 75, concepto = "Retiro familiar", rowVersionOrigen = a["rowVersion"] };
        var t = await Leer(await http.PostAsJsonAsync("transferencias", datos));
        t["tipo"]!.ToString().Should().Be("RetiroPropietario");
        (await http.PostAsJsonAsync("transferencias", datos)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var ahora = await Leer(await http.GetAsync("cuentas/resumen"));
        ahora["patrimonioTotal"]!.GetValue<decimal>().Should().Be(inicial["patrimonioTotal"]!.GetValue<decimal>());
        ahora["personal"]!.GetValue<decimal>().Should().Be(inicial["personal"]!.GetValue<decimal>() + 75);
        var lista = await Leer(await http.GetAsync("transferencias?espacio=Personal&tipo=RetiroPropietario&search=familiar&sortBy=monto"));
        lista["totalItems"]!.GetValue<int>().Should().Be(1);
        var caja = await Leer(await http.GetAsync($"caja/movimientos?cuentaId={a["id"]}&origen=Transferencia"));
        var id = caja["items"]![0]!["id"];
        caja["items"]![0]!["tipoTransferencia"]!.ToString().Should().Be("RetiroPropietario");
        var personal = await Leer(await http.GetAsync($"cuentas/{b["id"]}/movimientos"));
        personal["items"]![0]!["referenciaId"]!.ToString().Should().Be(t["id"]!.ToString());
        (await http.PostAsync($"caja/movimientos/{personal["items"]![0]!["id"]}/anular", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var resumen = await Leer(await http.GetAsync($"caja/resumen?cuentaId={a["id"]}"));
        resumen["egresos"]!.GetValue<decimal>().Should().Be(0);
        resumen["transferenciasEnviadas"]!.GetValue<decimal>().Should().Be(75);
        resumen["saldoFinal"]!.GetValue<decimal>().Should().Be(25);
        await Leer(await http.PostAsync($"caja/movimientos/{id}/anular", null));
        (await http.PostAsync($"caja/movimientos/{id}/anular", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Leer(await http.GetAsync($"transferencias/{t["id"]}")))["anuladaEn"].Should().NotBeNull();
        (await Leer(await http.GetAsync($"cuentas/{a["id"]}")))["saldo"]!.GetValue<decimal>().Should().Be(100);
        (await Leer(await http.GetAsync($"cuentas/{b["id"]}")))["saldo"]!.GetValue<decimal>().Should().Be(0);
        (await http.DeleteAsync($"cuentas/{b["id"]}")).EnsureSuccessStatusCode();
        (await Leer(await http.GetAsync($"cuentas/{b["id"]}/movimientos")))["totalItems"]!.GetValue<int>().Should().Be(2);
    }

    [Fact]
    public async Task ReversionSinFondos_NoDejaUnaSolaMitadContabilizada()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var a = (await Abrir(http, "Negocio", 20))["id"]!.GetValue<Guid>();
        var b = (await Abrir(http, "Personal", 0))["id"]!.GetValue<Guid>();
        Task<HttpResponseMessage> Transferir(Guid origen, Guid destino, decimal monto) => http.PostAsJsonAsync("transferencias",
            new { cuentaOrigenId = origen, cuentaDestinoId = destino, monto, concepto = "Ahorro" });
        (await Transferir(a, a, 10)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Transferir(a, b, 21)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var primero = await Leer(await Transferir(a, b, 20));
        (await Leer(await Transferir(b, a, 5)))["tipo"]!.ToString().Should().Be("AportePropietario");
        var lista = await Leer(await http.GetAsync($"caja/movimientos?cuentaId={a}&tipo=Egreso"));
        var movimiento = lista["items"]![0]!["id"];
        (await http.PostAsync($"caja/movimientos/{movimiento}/anular", null)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Leer(await http.GetAsync($"transferencias/{primero["id"]}")))["anuladaEn"].Should().BeNull();
        (await Leer(await http.GetAsync($"cuentas/{a}")))["saldo"]!.GetValue<decimal>().Should().Be(5);
        (await Leer(await http.GetAsync($"cuentas/{b}")))["saldo"]!.GetValue<decimal>().Should().Be(15);
        (await Leer(await http.GetAsync($"cuentas/{a}/movimientos")))["totalItems"]!.GetValue<int>().Should().Be(2);
    }

    [Fact]
    public async Task Aislamiento_NoPermiteTransferirNiConsultarCuentasAjenas()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var id = Guid.NewGuid();
        await using var db = api.Base(id);
        var ajena = new Cuenta { Nombre = "Cuenta privada", Espacio = Espacio.Negocio, SaldoInicial = 200 };
        db.AddRange(new Usuario { Id = id, Nombre = "Otro", Correo = "privado@example.test", PasswordHash = "inactivo" }, ajena);
        await db.SaveChangesAsync();
        var propia = await Abrir(http, "Negocio", 100);
        (await http.GetAsync($"cuentas/{ajena.Id}/movimientos")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await http.GetAsync($"caja/resumen?cuentaId={ajena.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await http.PostAsJsonAsync("transferencias", new
        { cuentaOrigenId = propia["id"], cuentaDestinoId = ajena.Id, monto = 100, concepto = "No permitido" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await db.Set<Cuenta>().AsNoTracking().SingleAsync()).Saldo.Should().Be(200);
        (await Leer(await http.GetAsync($"cuentas/{propia["id"]}")))["saldo"]!.GetValue<decimal>().Should().Be(100);
    }
}
