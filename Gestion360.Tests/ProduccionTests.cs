using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Gestion360.Domain;
using Microsoft.EntityFrameworkCore;
using static Gestion360.Tests.ComercioTests;

namespace Gestion360.Tests;

public sealed class ProduccionTests
{
    [Fact]
    public void Costeo_NoAcumulaRedondeoEnLaGananciaDelLote()
    {
        var costo = new Costeo(9, 1, 0, 3);
        costo.Unitario.Should().Be(3.33m);
        costo.GananciaUnidad(5).Should().Be(1.67m);
        costo.GananciaLote(5).Should().Be(5);
        costo.Margen(5).Should().Be(33.33m);
        costo.Participacion(9).Should().Be(90);
    }

    [Fact]
    public async Task Catalogos_ValidanVersionesArchivanYConservanAjustesDecimales()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var invalido = await http.PostAsJsonAsync("proveedores", new { razonSocial = "Ejemplo", ruc = "abc" });
        invalido.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await invalido.Content.ReadFromJsonAsync<JsonObject>())!["errors"]!["ruc"].Should().NotBeNull();
        var datos = new { razonSocial = "Insumos Prueba", ruc = "20665432108" };
        var prov = await Leer(await http.PostAsJsonAsync("proveedores", datos));
        var proveedorId = prov["id"]!.GetValue<Guid>();
        (await http.PostAsJsonAsync("proveedores", datos)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        prov["contacto"] = "María";
        await Leer(await http.PutAsJsonAsync($"proveedores/{proveedorId}", prov));
        (await http.PutAsJsonAsync($"proveedores/{proveedorId}", prov)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Leer(await http.GetAsync("proveedores?search=20665432108")))["totalItems"]!.GetValue<int>().Should().Be(1);
        var m = await Leer(await http.PostAsJsonAsync("materias-primas", new
        {
            nombre = "Hilo",
            unidad = "m",
            costo = 0.1m,
            stock = 2,
            stockMinimo = 1,
            proveedorId
        }));
        var id = m["id"]!.GetValue<Guid>();
        m["stock"] = 0.75m;
        var editado = await Leer(await http.PutAsJsonAsync($"materias-primas/{id}", m));
        var pagina = await Leer(await http.GetAsync($"materias-primas?proveedorId={proveedorId}&bajoMinimo=true&unidad=m&sortBy=stock"));
        pagina["totalItems"]!.GetValue<int>().Should().Be(1);
        var movimientos = await Leer(await http.GetAsync($"inventario/movimientos?materiaPrimaId={id}"));
        movimientos["items"]![0]!["cantidad"]!.GetValue<decimal>().Should().Be(-1.25m);
        movimientos["items"]![0]!["motivo"]!.ToString().Should().Be("ConteoFisico");
        editado["unidad"] = "g";
        (await http.PutAsJsonAsync($"materias-primas/{id}", editado)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await http.PatchAsync($"materias-primas/{id}/archivar", null)).EnsureSuccessStatusCode();
        (await http.GetAsync($"materias-primas/{id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await http.PatchAsync($"materias-primas/{id}/restaurar", null)).EnsureSuccessStatusCode();
        (await Leer(await http.GetAsync($"materias-primas/{id}")))["stock"]!.GetValue<decimal>().Should().Be(0.75m);
    }

    [Fact]
    public async Task Receta_AgregaRetiraYReactivaInsumoCalculaYSimulaSinEditarProducto()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var producto = await db.Set<Producto>().AsNoTracking().FirstAsync();
        var m = await db.Set<MateriaPrima>().SingleAsync(x => x.Unidad == UnidadMedida.m);
        var otro = await db.Set<MateriaPrima>().SingleAsync(x => x.Nombre == "Polera franela");
        var datos = new
        {
            nombre = "Mi receta",
            productoId = producto.Id,
            rendimiento = 2,
            manoObra = 3,
            costosIndirectos = 2,
            insumos = new[] { new { materiaPrimaId = m.Id, cantidad = 1.5m }, new { materiaPrimaId = otro.Id, cantidad = 2m } }
        };
        var ficha = await Leer(await http.PostAsJsonAsync("recetas", datos));
        var id = ficha["id"]!.GetValue<Guid>();
        var ruta = $"recetas/{id}";
        ficha["insumos"] = new JsonArray { new JsonObject { ["materiaPrimaId"] = m.Id, ["cantidad"] = 1.5m } };
        ficha = await Leer(await http.PutAsJsonAsync(ruta, ficha));
        ficha["insumos"]!.AsArray().Should().HaveCount(1);
        var costeo = await Leer(await http.GetAsync(ruta + "/costeo"));
        costeo["costoMateriales"]!.GetValue<decimal>().Should().Be(15);
        costeo["totalLote"]!.GetValue<decimal>().Should().Be(20);
        costeo["distribucion"]!["materialesPorcentaje"]!.GetValue<decimal>().Should().Be(75);
        var simulacion = await Leer(await http.GetAsync(ruta + "/simular-precio?precio=25"));
        simulacion["margen"]!.GetValue<decimal>().Should().Be(60);
        simulacion["gananciaUnidad"]!.GetValue<decimal>().Should().Be(15);
        simulacion["gananciaLote"]!.GetValue<decimal>().Should().Be(30);
        (await db.Set<Producto>().AsNoTracking().SingleAsync(x => x.Id == producto.Id)).Precio.Should().Be(producto.Precio);
        (await http.GetAsync(ruta + "/simular-precio?precio=0")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        ficha["insumos"]!.AsArray().Add(new JsonObject { ["materiaPrimaId"] = otro.Id, ["cantidad"] = 2 });
        await Leer(await http.PutAsJsonAsync(ruta, ficha));
        (await db.Set<RecetaInsumo>().IgnoreQueryFilters(["ArchivoLogico"]).CountAsync(i => i.RecetaId == id)).Should().Be(2);
        var pagina = await Leer(await http.GetAsync($"recetas?productoId={producto.Id}&search=Mi%20receta"));
        pagina["items"]![0]!["numeroInsumos"]!.GetValue<int>().Should().Be(2);
        (await http.DeleteAsync($"materias-primas/{m.Id}")).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await http.DeleteAsync(ruta)).EnsureSuccessStatusCode();
        (await http.PatchAsync(ruta + "/restaurar", null)).EnsureSuccessStatusCode();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Lote_ConsumeUnaSolaVezYPreservaProductoYCostoOriginal(bool inmediato)
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var receta = await db.Set<Receta>().AsNoTracking().FirstAsync();
        var producto = await db.Set<Producto>().AsNoTracking().SingleAsync(x => x.Id == receta.ProductoId);
        var insumos = await db.Set<RecetaInsumo>().Where(x => x.RecetaId == receta.Id).ToListAsync();
        var anteriores = await db.Set<MateriaPrima>().AsNoTracking().ToDictionaryAsync(m => m.Id);
        var falta = await Leer(await http.GetAsync($"recetas/{receta.Id}/disponibilidad?lotes=999"));
        falta["disponible"]!.GetValue<bool>().Should().BeFalse();
        falta["insumos"]![0]!["faltante"]!.GetValue<decimal>().Should().BePositive();
        (await http.PostAsJsonAsync("lotes", new { recetaId = receta.Id, numeroLotes = 999, responsable = "Luis" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var costo = (await Leer(await http.GetAsync($"recetas/{receta.Id}/costeo")))["totalLote"]!.GetValue<decimal>();
        var lote = await Leer(await http.PostAsJsonAsync("lotes", new
        {
            recetaId = receta.Id,
            numeroLotes = 1,
            responsable = "Luis",
            unidadesObtenidas = inmediato ? 9 : (int?)null,
            desperdicio = inmediato ? 1 : 0,
            motivo = inmediato ? "Falla" : null
        }));
        var id = lote["id"]!.GetValue<Guid>();
        if (!inmediato)
        {
            lote["estado"]!.ToString().Should().Be("EnProceso");
            (await db.Set<Producto>().AsNoTracking().SingleAsync(x => x.Id == producto.Id)).Stock.Should().Be(producto.Stock);
            (await http.DeleteAsync($"recetas/{receta.Id}")).StatusCode.Should().Be(HttpStatusCode.Conflict);
            var ficha = await Leer(await http.GetAsync($"recetas/{receta.Id}"));
            ficha["productoId"] = await db.Set<Producto>().Where(x => x.Id != producto.Id).Select(x => x.Id).FirstAsync();
            ficha["manoObra"] = 120;
            await Leer(await http.PutAsJsonAsync($"recetas/{receta.Id}", ficha));
            lote = await Leer(await http.PostAsJsonAsync($"lotes/{id}/terminar", new
            { unidadesObtenidas = 9, desperdicio = 1, motivo = "Falla", rowVersion = lote["rowVersion"] }));
        }
        lote["estado"]!.ToString().Should().Be("Terminado");
        lote["costoTotal"]!.GetValue<decimal>().Should().Be(costo);
        lote["rendimientoPorcentaje"]!.GetValue<decimal>().Should().Be(90);
        lote["consumos"]!.AsArray().Should().HaveCount(insumos.Count);
        (await http.PostAsJsonAsync($"lotes/{id}/terminar", new { unidadesObtenidas = 9 })).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await db.Set<Producto>().AsNoTracking().SingleAsync(x => x.Id == producto.Id)).Stock.Should().Be(producto.Stock + 9);
        foreach (var i in insumos)
            (await db.Set<MateriaPrima>().AsNoTracking().SingleAsync(m => m.Id == i.MateriaPrimaId)).Stock
                .Should().Be(anteriores[i.MateriaPrimaId].Stock - i.Cantidad);
        (await db.Set<MovimientoInventario>().CountAsync(x => x.LoteId == id)).Should().Be(insumos.Count + 1);
        var listado = await Leer(await http.GetAsync($"lotes?estado=Terminado&search=Luis&productoId={producto.Id}&periodo=mes-actual"));
        listado["totalItems"]!.GetValue<int>().Should().Be(1);
        (await Leer(await http.GetAsync($"lotes/{id}")))["productoId"]!.GetValue<Guid>().Should().Be(producto.Id);
    }

    [Fact]
    public async Task AnularCompra_ImpideRetirarInsumosYaConsumidos()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var compra = await db.Set<Compra>().AsNoTracking().SingleAsync(x => x.Comprobante == "DTF1-000016");
        var m = await db.Set<MateriaPrima>().SingleAsync(x => x.Nombre == "Film DTF");
        var ficha = await Leer(await http.GetAsync($"materias-primas/{m.Id}"));
        ficha["stock"] = 0;
        await Leer(await http.PutAsJsonAsync($"materias-primas/{m.Id}", ficha));
        (await http.PostAsync($"compras/{compra.Id}/anular", null)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await db.Set<MovimientoInventario>().AnyAsync(x => x.CompraId == compra.Id && x.Tipo == TipoMovimientoInventario.AnulacionCompra)).Should().BeFalse();
        (await db.Set<MovimientoFinanciero>().SingleAsync(x => x.CompraId == compra.Id)).AnuladoEn.Should().BeNull();
        (await db.Set<Compra>().SingleAsync(x => x.Id == compra.Id)).Situacion.Should().Be(EstadoCompra.Registrada);
    }
}
