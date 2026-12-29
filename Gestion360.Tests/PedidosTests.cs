using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Gestion360.Domain;
using Microsoft.EntityFrameworkCore;
using static Gestion360.Tests.ComercioTests;

namespace Gestion360.Tests;

public sealed class PedidosTests
{
    [Fact]
    public async Task Entrega_NoDuplicaPagosNiDeudaYLaAnulacionRevierteTodosLosCobros()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var producto = await db.Set<Producto>().SingleAsync(x => x.Sku == "MOU-ATK-PH");
        var cuenta = await db.Set<Cuenta>().SingleAsync(c => c.Nombre == "Caja tienda");
        var cliente = await Leer(await http.PostAsJsonAsync("clientes", new { nombre = "Cliente de prueba", tipo = "Persona" }));
        var clienteId = cliente["id"]!.GetValue<Guid>();
        var pedido = await Leer(await http.PostAsJsonAsync("pedidos", new
        {
            clienteId,
            canal = "WhatsApp",
            fechaEntrega = DateTime.UtcNow.AddDays(3),
            anticipo = 50,
            metodo = "Yape",
            cuentaId = cuenta.Id,
            items = new[] { new { productoId = producto.Id, cantidad = 1 } }
        }));
        var id = pedido["id"]!.GetValue<Guid>();
        var abono = new { documento = "Pedido", documentoId = id, monto = 20m, metodo = "Efectivo", cuentaId = cuenta.Id };
        (await http.PostAsJsonAsync("cobros", abono)).EnsureSuccessStatusCode();
        async Task Verificar(int stock, decimal recibido, decimal porCobrar)
        {
            (await db.Set<Producto>().AsNoTracking().SingleAsync(p => p.Id == producto.Id)).Stock.Should().Be(stock);
            (await db.Set<Cuenta>().AsNoTracking().SingleAsync(c => c.Id == cuenta.Id)).Saldo.Should().Be(cuenta.Saldo + recibido);
            var cartera = await Leer(await http.GetAsync($"cuentas-por-cobrar?clienteId={clienteId}"));
            cartera["kpis"]!["total"]!.GetValue<decimal>().Should().Be(porCobrar);
            (await Leer(await http.GetAsync($"clientes/{clienteId}")))["deuda"]!.GetValue<decimal>().Should().Be(porCobrar);
        }
        await Verificar(producto.Stock, 70, producto.Precio - 70);
        (await http.PatchAsJsonAsync($"pedidos/{id}/estado", new { estado = "Listo" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        foreach (var estado in new[] { "EnPreparacion", "Listo", "Entregado" })
            pedido = await Leer(await http.PatchAsJsonAsync($"pedidos/{id}/estado", new { estado }));
        pedido["historial"]!.AsArray().Should().HaveCount(4);
        var ventaId = pedido["ventaId"]!.GetValue<Guid>();
        await Verificar(producto.Stock - 1, 70, producto.Precio - 70);
        var final = abono with { documento = "Venta", documentoId = ventaId, monto = producto.Precio - 70 };
        (await http.PostAsJsonAsync("cobros", final with { monto = producto.Precio })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await http.PostAsJsonAsync("cobros", final)).EnsureSuccessStatusCode();
        await Verificar(producto.Stock - 1, producto.Precio, 0);
        var venta = await Leer(await http.GetAsync($"ventas/{ventaId}"));
        venta["estado"]!.ToString().Should().Be("Pagada");
        venta["cobros"]!.AsArray().Should().HaveCount(3);
        (await http.PostAsync($"ventas/{ventaId}/anular", null)).EnsureSuccessStatusCode();
        await Verificar(producto.Stock, 0, 0);
    }

    [Fact]
    public async Task Cancelacion_DevuelveAnticipoYAbonosUnaSolaVez()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var producto = await db.Set<Producto>().SingleAsync(p => p.Sku == "MOU-ATK-PH");
        var cuenta = await db.Set<Cuenta>().SingleAsync(c => c.Nombre == "Caja tienda");
        var clienteId = (await db.Set<Cliente>().FirstAsync()).Id;
        var pedido = await Leer(await http.PostAsJsonAsync("pedidos", new
        {
            clienteId,
            canal = "Tienda",
            fechaEntrega = DateTime.UtcNow.AddDays(1),
            cuentaId = cuenta.Id,
            items = new[] { new { productoId = producto.Id, cantidad = 1 } },
            anticipo = 30,
            metodo = "Efectivo"
        }));
        var id = pedido["id"]!.GetValue<Guid>();
        (await http.PostAsJsonAsync("cobros", new
        {
            documento = "Pedido",
            documentoId = id,
            cuentaId = cuenta.Id,
            metodo = "Yape",
            monto = 40
        })).EnsureSuccessStatusCode();
        (await http.PostAsync($"pedidos/{id}/cancelar", null)).EnsureSuccessStatusCode();
        (await http.PostAsync($"pedidos/{id}/cancelar", null)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var solicitudes = await Leer(await http.GetAsync($"devoluciones?pedidoId={id}"));
        var devolucion = solicitudes["items"]!.AsArray().Single()!;
        devolucion["monto"]!.GetValue<decimal>().Should().Be(70);
        var ruta = $"devoluciones/{devolucion["id"]}/aprobar";
        (await http.PostAsJsonAsync(ruta, new { cuentaId = cuenta.Id })).EnsureSuccessStatusCode();
        (await http.PostAsJsonAsync(ruta, new { cuentaId = cuenta.Id })).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await db.Set<Cuenta>().AsNoTracking().SingleAsync(c => c.Id == cuenta.Id)).Saldo.Should().Be(cuenta.Saldo);
    }

    [Fact]
    public async Task Reembolso_RespetaDescuentoUnidadesYArchivadoHistorico()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var p = await db.Set<Producto>().SingleAsync(p => p.Sku == "MOU-ATK-PH");
        var cuenta = await db.Set<Cuenta>().SingleAsync(c => c.Nombre == "Caja tienda");
        var venta = await Leer(await http.PostAsJsonAsync("ventas", new
        {
            cuentaId = cuenta.Id,
            metodo = "Efectivo",
            montoRecibido = 500,
            descuento = 5,
            items = new[] { new { productoId = p.Id, cantidad = 2 } }
        }));
        var ventaId = venta["id"]!.GetValue<Guid>();
        var datos = new { ventaId, productoId = p.Id, cantidad = 2, motivo = "Caja cerrada", solucion = "Reembolso", reingresarStock = true };
        var solicitud = await Leer(await http.PostAsJsonAsync("devoluciones", datos));
        solicitud["monto"]!.GetValue<decimal>().Should().Be(2 * p.Precio - 5);
        (await http.PostAsJsonAsync("devoluciones", datos)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var id = solicitud["id"]!.GetValue<Guid>();
        (await http.PostAsJsonAsync($"devoluciones/{id}/aprobar", new { cuentaId = cuenta.Id })).EnsureSuccessStatusCode();
        (await http.DeleteAsync($"devoluciones/{id}")).EnsureSuccessStatusCode();
        (await http.PostAsJsonAsync("devoluciones", datos)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await http.PostAsync($"ventas/{ventaId}/anular", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await db.Set<Producto>().AsNoTracking().SingleAsync(x => x.Id == p.Id)).Stock.Should().Be(p.Stock);
        (await db.Set<Cuenta>().AsNoTracking().SingleAsync(c => c.Id == cuenta.Id)).Saldo.Should().Be(cuenta.Saldo);
    }

    [Fact]
    public async Task VentaParcial_NotaCreditoReduceSaldoYCambioConsumeReemplazoSinEgreso()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var producto = await db.Set<Producto>().SingleAsync(p => p.Sku == "MOU-ATK-PH");
        var cuenta = await db.Set<Cuenta>().SingleAsync(c => c.Nombre == "Caja tienda");
        var clienteId = (await db.Set<Cliente>().FirstAsync()).Id;
        var venta = await Leer(await http.PostAsJsonAsync("ventas", new
        {
            cuentaId = cuenta.Id,
            clienteId,
            metodo = "Efectivo",
            montoRecibido = 300,
            items = new[] { new { productoId = producto.Id, cantidad = 2 } }
        }));
        var ventaId = venta["id"]!.GetValue<Guid>();
        foreach (var solucion in new[] { "NotaCredito", "Cambio" })
        {
            var solicitud = await Leer(await http.PostAsJsonAsync("devoluciones", new
            {
                ventaId,
                productoId = producto.Id,
                cantidad = 1,
                motivo = "Devolución",
                solucion,
                reingresarStock = solucion == "NotaCredito"
            }));
            var aprobada = await Leer(await http.PostAsJsonAsync($"devoluciones/{solicitud["id"]}/aprobar", new { }));
            if (solucion == "NotaCredito")
            {
                aprobada["creditoAplicado"]!.GetValue<decimal>().Should().Be(139.80m);
                aprobada["creditoDisponible"]!.GetValue<decimal>().Should().Be(80.10m);
            }
        }
        (await Leer(await http.GetAsync($"ventas/{ventaId}")))["saldoPendiente"]!.GetValue<decimal>().Should().Be(0);
        (await db.Set<Cuenta>().AsNoTracking().SingleAsync(c => c.Id == cuenta.Id)).Saldo.Should().Be(cuenta.Saldo + 300);
        (await db.Set<Producto>().AsNoTracking().SingleAsync(x => x.Id == producto.Id)).Stock.Should().Be(producto.Stock - 2);
    }

    [Fact]
    public async Task EditarPedido_SustituyeLineasSinExponerLasArchivadas()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var producto = await db.Set<Producto>().SingleAsync(p => p.Sku == "MOU-ATK-PH");
        var clienteId = (await db.Set<Cliente>().FirstAsync()).Id;
        var fechaEntrega = DateTime.UtcNow.AddDays(2);
        var pedido = await Leer(await http.PostAsJsonAsync("pedidos", new
        {
            clienteId,
            canal = "Tienda",
            fechaEntrega,
            items = new[] { new { productoId = producto.Id, cantidad = 1 } }
        }));
        var id = pedido["id"]!.GetValue<Guid>();
        var resultado = await Leer(await http.PutAsJsonAsync($"pedidos/{id}", new
        {
            clienteId,
            canal = "Instagram",
            fechaEntrega,
            items = new[] { new { productoId = producto.Id, cantidad = 3 } },
            rowVersion = pedido["rowVersion"]
        }));
        resultado["items"]!.AsArray().Should().HaveCount(1);
        resultado["total"]!.GetValue<decimal>().Should().Be(producto.Precio * 3);
        (await db.Set<PedidoDetalle>().IgnoreQueryFilters(["ArchivoLogico"]).CountAsync(x => x.PedidoId == id)).Should().Be(2);
    }
}
