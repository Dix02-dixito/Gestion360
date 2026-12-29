using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Gestion360.Domain;
using Microsoft.EntityFrameworkCore;
using static Gestion360.Tests.ComercioTests;

namespace Gestion360.Tests;

public sealed class ReportesTests
{
    [Fact]
    public void Abc_RespetaLimitesYNoSugiereLiquidarUnProductoAgotado()
    {
        AnalisisInventario.Clasificar(70, 0, 100).Should().Be(ClaseAbc.A);
        AnalisisInventario.Clasificar(20, 70, 100).Should().Be(ClaseAbc.B);
        AnalisisInventario.Clasificar(10, 90, 100).Should().Be(ClaseAbc.C);
        AnalisisInventario.Clasificar(0, 0, 0).Should().Be(ClaseAbc.C);
        AnalisisInventario.Recomendar(0, 2, 0, 0).Should().BeNull();
        AnalisisInventario.Recomendar(6, 3, 30, 15).Should().Be(AccionInventario.Reponer);
        AnalisisInventario.Recomendar(25, 3, 5, 5).Should().Be(AccionInventario.Liquidar);
    }

    private static decimal Suma(JsonObject pagina, string clave) =>
        pagina["items"]!.AsArray().Sum(x => x![clave]!.GetValue<decimal>());

    [Fact]
    public async Task SeisMeses_ConciliacionEntreReportesDashboardYProductos()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        Task<JsonObject> Informe(string ruta, string filtros = "") =>
            Obtener(http, $"reportes/{ruta}?periodo=ultimos-6-meses{filtros}");
        var resultado = await Informe("estado-resultados");
        var comparativo = await Informe("comparativo-mensual");
        var margen = await Informe("margen-mensual");
        var porMetodo = await Informe("ventas-por-metodo");
        var productos = await Informe("rendimiento-productos", "&pageSize=100");
        var recomendaciones = await Informe("recomendaciones", "&sortBy=montoInmovilizado");
        var dashboard = await Obtener(http, "negocio/dashboard?periodo=ultimos-6-meses");
        comparativo["items"]!.AsArray().Should().HaveCount(6);
        margen["items"]!.AsArray().Should().HaveCount(6);
        porMetodo["items"]!.AsArray().Should().HaveCount(5);
        productos["items"]!.AsArray().Should().HaveCount(15);
        recomendaciones["totalItems"]!.GetValue<int>().Should().BePositive();
        Suma(comparativo, "gananciaNeta").Should().Be(resultado["gananciaNeta"]!.GetValue<decimal>());
        Suma(margen, "gananciaNeta").Should().Be(resultado["gananciaNeta"]!.GetValue<decimal>());
        Suma(porMetodo, "ventas").Should().Be(resultado["ventas"]!.GetValue<decimal>());
        Suma(productos, "ventas").Should().Be(resultado["ventasNetas"]!.GetValue<decimal>());
        Suma(productos, "ganancia").Should().Be(resultado["gananciaBruta"]!.GetValue<decimal>());
        resultado["gananciaNeta"]!.GetValue<decimal>().Should().Be(dashboard["kpis"]!["ganancias"]!["valor"]!.GetValue<decimal>());
        resultado["gastos"]!.GetValue<decimal>().Should().Be(6 * (1050m + 95m));
        var pagina = await Informe("rendimiento-productos", "&pageSize=1&sortBy=ventas&sortDir=desc");
        pagina["margenVsUnidades"]!.AsArray().Should().HaveCount(15);
        pagina["items"]!.AsArray().Should().HaveCount(1);
        var item = pagina["items"]![0]!;
        item["clasificacion"]!.ToString().Should().Be("A");
        var porSku = await Informe("rendimiento-productos", $"&search={item["sku"]}&clasificacion=A");
        porSku["items"]![0]!["productoId"]!.ToString().Should().Be(item["productoId"]!.ToString());
        (await http.GetAsync("reportes/recomendaciones?desde=2026-01-01&periodo=mes-actual")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await http.GetAsync("reportes/comparativo-mensual?pageSize=0")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static async Task<JsonObject> Obtener(HttpClient http, string ruta) => await Leer(await http.GetAsync(ruta));

    [Fact]
    public async Task EstadoResultados_ConciliaUnaDevolucionYExcluyeComprasYTransferencias()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var producto = await db.Set<Producto>().FirstAsync(x => x.Stock > 2 && x.Precio < 500);
        var cuentaId = await db.Set<Cuenta>().Where(c => c.Espacio == Espacio.Negocio).Select(c => c.Id).FirstAsync();
        var destino = await db.Set<Cuenta>().Where(c => c.Espacio == Espacio.Personal).Select(c => c.Id).FirstAsync();
        var categoriaId = await db.Set<CategoriaFinanciera>().Where(c => c.Tipo == TipoMovimiento.Ingreso).Select(c => c.Id).FirstAsync();
        const string ruta = "reportes/estado-resultados?periodo=mes-actual";
        var inicial = await Obtener(http, ruta);
        var movimiento = await Leer(await http.PostAsJsonAsync("finanzas/movimientos",
            new { tipo = "Ingreso", categoriaId, cuentaId, monto = 250, descripcion = "Servicio de montaje" }));
        await Leer(await http.PostAsJsonAsync("transferencias",
            new { cuentaOrigenId = cuentaId, cuentaDestinoId = destino, monto = 30, concepto = "Retiro" }));
        await Leer(await http.PostAsJsonAsync("compras", new
        {
            producto.ProveedorId,
            comprobante = "COM-501",
            condicion = "Contado",
            cuentaId,
            items = new[] { new { tipo = "Producto", productoId = producto.Id, cantidad = 1, costoUnitario = 5 } }
        }));
        var venta = await Leer(await http.PostAsJsonAsync("ventas", new
        {
            metodo = "Yape",
            cuentaId,
            montoRecibido = producto.Precio * 2,
            items = new[] { new { productoId = producto.Id, cantidad = 2 } }
        }));
        var devolucion = await Leer(await http.PostAsJsonAsync("devoluciones", new
        {
            ventaId = venta["id"],
            productoId = producto.Id,
            cantidad = 1,
            motivo = "En caja",
            solucion = "Reembolso",
            reingresarStock = true
        }));
        await Leer(await http.PostAsJsonAsync($"devoluciones/{devolucion["id"]}/aprobar", new { cuentaId }));
        var cobroId = venta["cobros"]![0]!["id"]!.GetValue<Guid>();
        var devolucionId = devolucion["id"]!.GetValue<Guid>();
        var clasificados = await (from m in db.Set<MovimientoFinanciero>()
                                  join c in db.Set<CategoriaFinanciera>() on m.CategoriaFinancieraId equals c.Id
                                  where m.CobroId == cobroId || m.DevolucionId == devolucionId
                                  select c.Nombre).ToListAsync();
        clasificados.Should().BeEquivalentTo("Ventas y anticipos", "Devoluciones");
        var final = await Obtener(http, ruta);
        decimal Variacion(string campo) => final[campo]!.GetValue<decimal>() - inicial[campo]!.GetValue<decimal>();
        Variacion("ventasNetas").Should().Be(producto.Precio);
        Variacion("costoVentas").Should().Be(producto.Costo);
        Variacion("otrosIngresos").Should().Be(250);
        Variacion("gastos").Should().Be(0);
        Variacion("gananciaNeta").Should().Be(250 + producto.Precio - producto.Costo);
        await Leer(await http.PostAsync($"caja/movimientos/{movimiento["id"]}/anular", null));
        final = await Obtener(http, ruta);
        Variacion("gananciaNeta").Should().Be(producto.Precio - producto.Costo);
    }
}
