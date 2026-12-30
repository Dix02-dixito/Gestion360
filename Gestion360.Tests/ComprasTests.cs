using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Gestion360.Domain;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using static Gestion360.Tests.ComercioTests;

namespace Gestion360.Tests;

public sealed class ComprasTests
{
    [Fact]
    public async Task Proveedores_AceptanVariosSinRucYConservanLaUnicidadCuandoSeIndica()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar(conEjemplos: true);
        await ApiPruebas.Entrar(http);
        var proveedor = await Leer(await http.PostAsJsonAsync("proveedores", new { razonSocial = "Taller primero" }));
        proveedor["ruc"].Should().BeNull();
        foreach (var ruc in new string?[] { "", null, "  " })
        {
            var otro = await Leer(await http.PostAsJsonAsync("proveedores", new { razonSocial = "Taller " + Guid.NewGuid(), ruc }));
            otro["ruc"].Should().BeNull();
        }
        var invalido = await http.PostAsJsonAsync("proveedores", new { razonSocial = "Taller", ruc = "2012345678X" });
        invalido.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await invalido.Content.ReadFromJsonAsync<JsonObject>())!["errors"]!["ruc"].Should().NotBeNull();

        var ruta = $"proveedores/{proveedor["id"]}";
        const string numero = "20123457890";
        proveedor["ruc"] = numero;
        proveedor = await Leer(await http.PutAsJsonAsync(ruta, proveedor));
        proveedor.Remove("ruc");
        proveedor = await Leer(await http.PutAsJsonAsync(ruta, proveedor));
        proveedor["ruc"]!.ToString().Should().Be(numero);
        var repetido = new { razonSocial = "Taller distinto", ruc = numero };
        (await http.PostAsJsonAsync("proveedores", repetido)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        proveedor["ruc"] = null;
        (await Leer(await http.PutAsJsonAsync(ruta, proveedor)))["ruc"].Should().BeNull();
        (await http.PostAsJsonAsync("proveedores", repetido)).EnsureSuccessStatusCode();
        (await Leer(await http.GetAsync("proveedores?search=Taller&sortBy=ruc")))["totalItems"]!.GetValue<int>().Should().BeGreaterThanOrEqualTo(5);
    }

    [Fact]
    public void PagoProveedor_RespetaSaldoYCentimos()
    {
        var deuda = new CuentaPorPagar { Total = 10, SaldoPendiente = 10 };
        var ahora = DateTime.UtcNow;
        deuda.AplicarPago(4.55m, ahora);
        deuda.SaldoPendiente.Should().Be(5.45m);
        deuda.PagadaEn.Should().BeNull();
        foreach (var monto in new[] { 5.46m, -1m, 0m, 0.011m })
            Assert.Throws<InvalidOperationException>(() => deuda.AplicarPago(monto, ahora));
        deuda.AplicarPago(5.45m, ahora);
        deuda.SaldoPendiente.Should().Be(0);
        deuda.PagadaEn.Should().Be(ahora);
    }

    [Fact]
    public async Task Contado_SumaAmbosTiposDescuentaUnaVezYRevierteTodo()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var cuenta = await db.Set<Cuenta>().AsNoTracking().SingleAsync(x => x.Nombre == "Caja tienda");
        var p = await db.Set<Producto>().AsNoTracking().FirstAsync();
        var m = await db.Set<MateriaPrima>().AsNoTracking().SingleAsync(x => x.Unidad == UnidadMedida.m);
        var datos = new
        {
            p.ProveedorId,
            comprobante = "F001-AB123",
            condicion = "Contado",
            cuentaId = cuenta.Id,
            items = new object[] {
                new { tipo = "Producto", productoId = p.Id, cantidad = 2, costoUnitario = 25 },
                new { tipo = "MateriaPrima", materiaPrimaId = m.Id, cantidad = 1.25m, costoUnitario = 3.50m }
            }
        };
        var compra = await Leer(await http.PostAsJsonAsync("compras", datos));
        var id = compra["id"]!.GetValue<Guid>();
        compra["total"]!.GetValue<decimal>().Should().Be(54.38m);
        compra["items"]!.AsArray().Should().HaveCount(2);
        compra["cuentaPorPagarId"].Should().BeNull();
        async Task Revisar(int factor)
        {
            (await db.Set<Cuenta>().AsNoTracking().SingleAsync(x => x.Id == cuenta.Id)).Saldo.Should().Be(cuenta.Saldo - 54.38m * factor);
            (await db.Set<Producto>().AsNoTracking().SingleAsync(x => x.Id == p.Id)).Stock.Should().Be(p.Stock + 2 * factor);
            (await db.Set<MateriaPrima>().AsNoTracking().SingleAsync(x => x.Id == m.Id)).Stock.Should().Be(m.Stock + 1.25m * factor);
        }
        await Revisar(1);
        (await db.Set<MovimientoInventario>().CountAsync(x => x.CompraId == id)).Should().Be(2);
        (await http.PostAsJsonAsync("compras", datos)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var pagina = await Leer(await http.GetAsync("compras?search=AB123&estado=Registrada&condicion=Contado&sortBy=total&pageSize=1"));
        pagina["totalItems"]!.GetValue<int>().Should().Be(1);
        (await Leer(await http.PostAsync($"compras/{id}/anular", null)))["estado"]!.ToString().Should().Be("Anulada");
        (await http.PostAsync($"compras/{id}/anular", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        await Revisar(0);
        (await db.Set<MovimientoInventario>().CountAsync(x => x.CompraId == id)).Should().Be(4);
        var egreso = await db.Set<MovimientoFinanciero>().SingleAsync(x => x.CompraId == id);
        egreso.AnuladoEn.Should().NotBeNull();
        (await db.Set<MovimientoFinanciero>().SingleAsync(x => x.MovimientoOrigenId == egreso.Id)).Monto.Should().Be(54.38m);
    }

    [Fact]
    public async Task CompraInvalida_NoRegistraNiMueveStock()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var cuenta = await db.Set<Cuenta>().FirstAsync(x => x.Espacio == Espacio.Negocio);
        var personal = await db.Set<Cuenta>().FirstAsync(x => x.Espacio == Espacio.Personal);
        var p = await db.Set<Producto>().AsNoTracking().FirstAsync();
        var n = await db.Set<MovimientoInventario>().CountAsync();
        async Task Invalida(Guid cuentaId, decimal cantidad, decimal costo, Guid productoId)
        {
            var res = await http.PostAsJsonAsync("compras", new
            {
                p.ProveedorId,
                comprobante = "NO-GUARDAR",
                condicion = "Contado",
                cuentaId,
                items = new[] { new { tipo = "Producto", productoId, cantidad, costoUnitario = costo } }
            });
            res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await res.Content.ReadFromJsonAsync<JsonObject>())!["errors"].Should().NotBeNull();
        }
        await Invalida(cuenta.Id, 1, cuenta.Saldo + 1, p.Id);
        await Invalida(personal.Id, 1, 2, p.Id);
        await Invalida(cuenta.Id, 0.5m, 5, p.Id);
        await Invalida(cuenta.Id, 1, 0, p.Id);
        await Invalida(cuenta.Id, 2, 3, Guid.NewGuid());
        (await db.Set<Compra>().AnyAsync(x => x.Comprobante == "NO-GUARDAR")).Should().BeFalse();
        (await db.Set<MovimientoInventario>().CountAsync()).Should().Be(n);
        (await db.Set<Producto>().AsNoTracking().SingleAsync(x => x.Id == p.Id)).Stock.Should().Be(p.Stock);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(30)]
    public async Task Credito_VencimientoEnLimaAbonosAnulacionYDeuda(int plazo)
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var proveedor = await Leer(await http.PostAsJsonAsync("proveedores", new { razonSocial = "Crédito Lima" }));
        var proveedorId = proveedor["id"]!.GetValue<Guid>();
        var cuentas = await db.Set<Cuenta>().AsNoTracking().Where(x => x.Espacio == Espacio.Negocio).OrderBy(x => x.Nombre).ToListAsync();
        var productoId = await db.Set<Producto>().Select(x => x.Id).FirstAsync();
        var hoyLima = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).Date;
        var fecha = new DateTimeOffset(hoyLima.AddHours(10), TimeSpan.FromHours(-5)).AddDays(-plazo);
        var compra = await Leer(await http.PostAsJsonAsync("compras", new
        {
            proveedorId,
            comprobante = "F-PLAZO",
            fecha,
            condicion = $"Credito{plazo}",
            items = new[] { new { tipo = "Producto", productoId, cantidad = 2, costoUnitario = 30 } }
        }));
        var id = compra["id"]!.GetValue<Guid>();
        var deudaId = compra["cuentaPorPagarId"]!.GetValue<Guid>();
        compra["vencimiento"]!.GetValue<DateTime>().Should().Be(fecha.AddDays(plazo).UtcDateTime);
        (await http.DeleteAsync($"proveedores/{proveedorId}")).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var ruta = $"cuentas-por-pagar?proveedorId={proveedorId}&search=PLAZO&pageSize=1&sortBy=fecha";
        api.Reloj.Adelanto = fecha.AddDays(plazo).AddHours(13) - DateTimeOffset.UtcNow;
        var hoy = await Leer(await http.GetAsync(ruta + "&estado=Pendiente"));
        hoy["kpis"]!["proximosSieteDias"]!.GetValue<decimal>().Should().Be(60);
        api.Reloj.Adelanto += TimeSpan.FromHours(2);
        var vencida = await Leer(await http.GetAsync(ruta + "&estado=Vencida"));
        vencida["kpis"]!["vencido"]!.GetValue<decimal>().Should().Be(60);
        var version = vencida["items"]![0]!["rowVersion"]!.ToString();
        Task<HttpResponseMessage> Pagar(int monto, int origen, string? rowVersion = null) =>
            http.PostAsJsonAsync("pagos-proveedor", new { cuentaPorPagarId = deudaId, monto, cuentaId = cuentas[origen].Id, rowVersion });
        (await Pagar(61, 0)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await Leer(await Pagar(25, 0, version));
        (await Pagar(35, 1, version)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var ficha = await Leer(await http.GetAsync($"proveedores/{proveedorId}"));
        ficha["deuda"]!.GetValue<decimal>().Should().Be(35);
        await Leer(await Pagar(35, 1));
        var pagado = await Leer(await http.GetAsync(ruta + "&estado=Pagado"));
        pagado["kpis"]!["pagadoMes"]!.GetValue<decimal>().Should().Be(60);
        (await Pagar(1, 1)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var anulada = await Leer(await http.PostAsync($"compras/{id}/anular", null));
        anulada["pagos"]!.AsArray().All(p => p!["anuladoEn"] != null).Should().BeTrue();
        (await Leer(await http.GetAsync(ruta)))["totalItems"]!.GetValue<int>().Should().Be(0);
        foreach (var c in cuentas)
            (await db.Set<Cuenta>().AsNoTracking().SingleAsync(x => x.Id == c.Id)).Saldo.Should().Be(c.Saldo);
        (await http.DeleteAsync($"proveedores/{proveedorId}")).EnsureSuccessStatusCode();
        (await http.PatchAsync($"proveedores/{proveedorId}/restaurar", null)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Adjunto_ValidaContenidoOptimizaFotoYProtegePdf()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var id = await db.Set<Compra>().Select(c => c.Id).FirstAsync();
        async Task<HttpResponseMessage> Subir(byte[] bytes, string nombre)
        {
            using var form = new MultipartFormDataContent();
            form.Add(new ByteArrayContent(bytes), "archivo", nombre);
            return await http.PostAsync($"compras/{id}/adjunto", form);
        }
        (await Subir("%PDF-1.7\n%%EOF"u8.ToArray(), "falso.pdf")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var imagen = new Image<Rgba32>(1800, 900, Color.Green);
        using var datos = new MemoryStream();
        await imagen.SaveAsPngAsync(datos);
        var foto = await Leer(await Subir(datos.ToArray(), "foto.png"));
        foto["ancho"]!.GetValue<int>().Should().Be(1600);
        foto["contentType"]!.ToString().Should().Be("image/webp");
        var venta = await db.Set<Venta>().Select(v => v.Id).FirstAsync();
        var bytes = await http.GetByteArrayAsync($"ventas/{venta}/comprobante");
        var adjunto = await Leer(await Subir(bytes, "factura.pdf"));
        var archivo = adjunto["url"]!.ToString();
        (await http.GetAsync(foto["url"]!.ToString())).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await http.GetByteArrayAsync(archivo)).Should().Equal(bytes);
        using var anonimo = api.CreateClient();
        (await anonimo.GetAsync(archivo)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await Leer(await http.GetAsync($"compras/{id}")))["adjuntoId"]!.ToString().Should().Be(adjunto["id"]!.ToString());
    }

    [Fact]
    public async Task Aislamiento_BloqueaLecturasPagosYConsumosDeOtroAdministrador()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var cuenta = await db.Set<Cuenta>().FirstAsync(x => x.Espacio == Espacio.Negocio);
        var proveedorId = await db.Set<Proveedor>().Select(x => x.Id).FirstAsync();
        var propietario = Guid.NewGuid();
        await using var otra = api.Base(propietario);
        var privado = new Proveedor { RazonSocial = "Solo privado", Ruc = "20444000123" };
        var insumo = new MateriaPrima { Nombre = "Otro insumo", Unidad = UnidadMedida.und, StockInicial = 10 };
        var compra = new Compra
        {
            ProveedorId = privado.Id,
            NombreProveedor = privado.RazonSocial,
            Comprobante = "OTRO-001",
            Fecha = DateTime.UtcNow,
            Total = 100,
            Condicion = CondicionCompra.Credito15
        };
        var deuda = new CuentaPorPagar
        {
            CompraId = compra.Id,
            Total = 100,
            SaldoPendiente = 100,
            Vencimiento = compra.Fecha.AddDays(15)
        };
        otra.AddRange(new Usuario { Id = propietario, Correo = "otro@example.test", Nombre = "Otro", PasswordHash = "inactivo" },
            privado, insumo, compra, deuda);
        await otra.SaveChangesAsync();
        (await http.GetAsync($"compras/{compra.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await http.PostAsync($"compras/{compra.Id}/anular", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await http.PatchAsync($"proveedores/{privado.Id}/archivar", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await http.PostAsJsonAsync("pagos-proveedor", new { cuentaPorPagarId = deuda.Id, cuentaId = cuenta.Id, monto = 25 }))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await http.PostAsJsonAsync("compras", new
        {
            proveedorId,
            comprobante = "OTRA",
            condicion = "Credito15",
            items = new[] { new { tipo = "MateriaPrima", materiaPrimaId = insumo.Id, cantidad = 2, costoUnitario = 1 } }
        })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var pagina = await Leer(await http.GetAsync("cuentas-por-pagar?search=OTRO-001"));
        pagina["kpis"]!["porPagar"]!.GetValue<decimal>().Should().Be(0);
        (await otra.Set<MateriaPrima>().AsNoTracking().SingleAsync()).Stock.Should().Be(10);
        (await otra.Set<CuentaPorPagar>().AsNoTracking().SingleAsync()).SaldoPendiente.Should().Be(100);
        (await db.Set<Cuenta>().AsNoTracking().SingleAsync(x => x.Id == cuenta.Id)).Saldo.Should().Be(cuenta.Saldo);
    }
}
