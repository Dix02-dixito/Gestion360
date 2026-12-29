using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Gestion360.Domain;
using Microsoft.EntityFrameworkCore;

namespace Gestion360.Tests;

public sealed class ComercioTests
{
    [Fact]
    public void Igv_CierraHastaElUltimoCentimo()
    {
        var conIgv = CalculoVenta.Calcular([29.99m, 20.01m, 75.00m], 7m, true);
        conIgv.Total.Should().Be(118);
        conIgv.Igv.Should().Be(18);
        conIgv.BaseImponible.Should().Be(100);
        var sinIgv = CalculoVenta.Calcular([33.33m, 33.33m, 33.35m], 0.01m, false);
        sinIgv.Total.Should().Be(118);
        sinIgv.Lineas.Sum(l => l.Descuento).Should().Be(0.01m);
        sinIgv.Lineas.Sum(l => l.Total).Should().Be(sinIgv.Total);
        Assert.Throws<ArgumentOutOfRangeException>(() => CalculoVenta.Calcular([60m], 61, true));
    }

    [Fact]
    public void Pedido_NoPuedeSaltarPasosNiReabrirse()
    {
        FlujoPedido.Permitido(EstadoPedido.Pendiente, EstadoPedido.Listo).Should().BeFalse();
        FlujoPedido.Permitido(EstadoPedido.EnPreparacion, EstadoPedido.Listo).Should().BeTrue();
        FlujoPedido.Permitido(EstadoPedido.Entregado, EstadoPedido.Cancelado).Should().BeFalse();
        FlujoPedido.Permitido(EstadoPedido.Cancelado, EstadoPedido.Pendiente).Should().BeFalse();
    }

    internal static async Task<JsonObject> Leer(HttpResponseMessage respuesta)
    {
        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.IsSuccessStatusCode.Should().BeTrue("{0} devolvió {1}: {2}", respuesta.RequestMessage!.RequestUri, respuesta.StatusCode, texto);
        return JsonNode.Parse(texto)!.AsObject();
    }

    [Fact]
    public async Task Listados_FiltrosSeriesYTotalesFuncionanConDatosDemo()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var productos = await Leer(await http.GetAsync("productos?pageSize=2&sortBy=precio&sortDir=desc"));
        productos["totalItems"]!.GetValue<int>().Should().Be(15);
        productos["items"]!.AsArray().Should().HaveCount(2);
        var id = productos["items"]![0]!["id"]!.GetValue<Guid>();
        var ficha = await Leer(await http.GetAsync($"productos/{id}"));
        ficha["ventasSeisMeses"]!.AsArray().Should().HaveCount(6);
        var inventario = await Leer(await http.GetAsync("inventario/existencias?pageSize=1"));
        await using var db = api.Base();
        var stock = await db.Set<Producto>().ToListAsync();
        inventario["valorTotal"]!.GetValue<decimal>().Should().Be(stock.Sum(p => p.Costo * p.Stock));
        inventario["unidadesTotales"]!.GetValue<int>().Should().Be(stock.Sum(p => p.Stock));
        var ventas = await Leer(await http.GetAsync("ventas?estado=Parcial&pageSize=1"));
        ventas["kpis"]!["cantidad"]!.GetValue<int>().Should().Be(5);
        ventas["items"]!.AsArray().Should().HaveCount(1);
        foreach (var ruta in new[] { "clientes", "categorias", "pos/productos", "inventario/movimientos", "pedidos", "cuentas-por-cobrar", "devoluciones" })
        {
            var datos = await Leer(await http.GetAsync(ruta + "?page=1&pageSize=2"));
            datos["items"]!.AsArray().Should().HaveCount(2);
            datos["totalItems"]!.GetValue<int>().Should().BeGreaterThan(1);
        }
        var tablero = (await http.GetFromJsonAsync<JsonArray>("pedidos/kanban?pageSize=1"))!;
        tablero.Sum(x => x!["conteo"]!.GetValue<int>()).Should().Be(12);
        var dashboard = await Leer(await http.GetAsync("negocio/dashboard?periodo=ultimos-6-meses"));
        var meses = dashboard["ventasMensuales"]!.AsArray();
        meses.Should().HaveCount(6);
        meses.Sum(m => m!["monto"]!.GetValue<decimal>()).Should().Be(dashboard["kpis"]!["ventasTotales"]!["valor"]!.GetValue<decimal>());
        (await http.GetAsync("negocio/dashboard?periodo=falso")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await http.GetAsync("ventas?desde=2026-02-01&hasta=2026-01-01")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Venta_CobraSoloElNetoGeneraPdfYSeRevierteUnaVez()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var producto = await db.Set<Producto>().SingleAsync(x => x.Sku == "MOU-ATK-PH");
        var cuenta = await db.Set<Cuenta>().SingleAsync(c => c.Nombre == "Caja tienda");
        var venta = await Leer(await http.PostAsJsonAsync("ventas", new
        {
            items = new[] { new { productoId = producto.Id, cantidad = 2 } },
            metodo = "Efectivo",
            montoRecibido = 500,
            cuentaId = cuenta.Id,
            descuento = 9.80m
        }));
        venta["cliente"]!.GetValue<string>().Should().Be("Cliente mostrador");
        venta["total"]!.GetValue<decimal>().Should().Be(430);
        venta["vuelto"]!.GetValue<decimal>().Should().Be(70);
        var id = venta["id"]!.GetValue<Guid>();
        async Task Verificar(int cantidad, decimal saldo)
        {
            (await db.Set<Producto>().AsNoTracking().SingleAsync(x => x.Id == producto.Id)).Stock.Should().Be(cantidad);
            (await db.Set<Cuenta>().AsNoTracking().SingleAsync(x => x.Id == cuenta.Id)).Saldo.Should().Be(saldo);
        }
        await Verificar(producto.Stock - 2, cuenta.Saldo + 430);
        var comprobante = await http.GetAsync($"ventas/{id}/comprobante");
        comprobante.EnsureSuccessStatusCode();
        comprobante.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        var bytes = await comprobante.Content.ReadAsByteArrayAsync();
        bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8).Should().BeTrue();
        bytes.Length.Should().BeGreaterThan(1000);
        (await Leer(await http.PostAsync($"ventas/{id}/anular", null)))["estado"]!.ToString().Should().Be("Anulada");
        (await http.PostAsync($"ventas/{id}/anular", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        await Verificar(producto.Stock, cuenta.Saldo);
        var movimientos = await db.Set<MovimientoInventario>().Where(m => m.VentaId == id).ToListAsync();
        movimientos.Should().HaveCount(2);
        movimientos.Sum(m => m.Cantidad).Should().Be(0);
    }

    [Fact]
    public async Task Venta_RechazaStockInsuficienteDescuentosYCuentaPersonalSinCambios()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var productos = await db.Set<Producto>().Where(x => x.Stock > 1).Take(2).ToListAsync();
        var cuenta = await db.Set<Cuenta>().SingleAsync(c => c.Nombre == "Caja tienda");
        var personal = await db.Set<Cuenta>().FirstAsync(c => c.Espacio == Espacio.Personal);
        var antes = await db.Set<MovimientoInventario>().CountAsync();
        foreach (var (cantidad, descuento, cuentaId) in new[] { (99999, 0, cuenta.Id), (1, 99999, cuenta.Id), (1, 0, personal.Id) })
        {
            var error = await http.PostAsJsonAsync("ventas", new
            {
                items = new[] { new { productoId = productos[0].Id, cantidad = 1 }, new { productoId = productos[1].Id, cantidad } },
                metodo = "Efectivo",
                montoRecibido = 50000,
                cuentaId,
                descuento
            });
            error.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }
        (await db.Set<Venta>().CountAsync()).Should().Be(50);
        (await db.Set<MovimientoInventario>().CountAsync()).Should().Be(antes);
        (await db.Set<Producto>().AsNoTracking().SingleAsync(x => x.Id == productos[0].Id)).Stock.Should().Be(productos[0].Stock);
        (await db.Set<Cuenta>().AsNoTracking().SingleAsync(x => x.Id == cuenta.Id)).Saldo.Should().Be(cuenta.Saldo);
    }
}
