using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ClosedXML.Excel;
using FluentAssertions;
using Gestion360.Domain;
using Microsoft.EntityFrameworkCore;
using static Gestion360.Tests.ComercioTests;

namespace Gestion360.Tests;

public sealed class InventarioTests
{
    [Fact]
    public async Task Catalogo_ValidaSkuAjustesConcurrenciaYArchivado()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var categoria = await Leer(await http.PostAsJsonAsync("categorias", new { nombre = "Estampados", color = "#008080" }));
        var idCat = categoria["id"]!.GetValue<Guid>();
        var datos = new { nombre = "Polo DTF", sku = "dtf-45", categoriaId = idCat, precio = 59, costo = 20, stockInicial = 5 };
        var producto = await Leer(await http.PostAsJsonAsync("productos", datos));
        var id = producto["id"]!.GetValue<Guid>();
        (await http.PostAsJsonAsync("productos", datos)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await http.PostAsJsonAsync("productos", datos with { sku = "otro", precio = 19 })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var ajuste = new { productoId = id, cantidad = 6, aumentar = false, motivo = "Muestra", rowVersion = producto["rowVersion"] };
        (await http.PostAsJsonAsync("inventario/ajustes", ajuste)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var aplicado = await Leer(await http.PostAsJsonAsync("inventario/ajustes", ajuste with { cantidad = 5 }));
        aplicado["stock"]!.GetValue<int>().Should().Be(0);
        (await http.PostAsJsonAsync("inventario/ajustes", ajuste with { aumentar = true })).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var consulta = await Leer(await http.GetAsync($"productos/{id}"));
        consulta["producto"]!["situacion"]!.ToString().Should().Be("Agotado");
        consulta["movimientos"]!["items"]![0]!["motivo"]!.ToString().Should().Be("Muestra");
        var pos = await Leer(await http.GetAsync($"pos/productos?categoriaId={idCat}"));
        pos["totalItems"]!.GetValue<int>().Should().Be(0);
        var editar = new { datos.nombre, datos.sku, datos.categoriaId, datos.costo, precio = 70, rowVersion = aplicado["rowVersion"] };
        (await Leer(await http.PutAsJsonAsync($"productos/{id}", editar)))["precio"]!.GetValue<decimal>().Should().Be(70);
        (await http.PatchAsync($"categorias/{idCat}/archivar", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await http.DeleteAsync($"productos/{id}")).EnsureSuccessStatusCode();
        (await http.GetAsync($"productos/{id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await http.PatchAsync($"categorias/{idCat}/archivar", null)).EnsureSuccessStatusCode();
        (await http.PatchAsync($"categorias/{idCat}/restaurar", null)).EnsureSuccessStatusCode();
        (await http.PatchAsync($"productos/{id}/restaurar", null)).EnsureSuccessStatusCode();
        (await http.GetAsync($"productos/{id}")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task PlantillaExcel_RechazaUnaFilaInvalidaSinGuardarLasAnteriores()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        foreach (var razonSocial in new[] { "Sin número", "Otro taller" })
            (await http.PostAsJsonAsync("proveedores", new { razonSocial })).EnsureSuccessStatusCode();
        var bytes = await http.GetByteArrayAsync("productos/plantilla-importacion");
        async Task<HttpResponseMessage> Enviar(bool invalida = false)
        {
            using var fuente = new MemoryStream(bytes);
            using var libro = new XLWorkbook(fuente);
            var hoja = libro.Worksheet("Productos");
            var categoria = libro.Worksheet("Referencias").Cell(2, 1).GetString();
            for (var i = 2; i <= 3; i++)
            {
                hoja.Cell(i, 1).Value = $"EXCEL-{i}";
                hoja.Cell(i, 2).Value = "Nuevo producto";
                hoja.Cell(i, 3).Value = categoria;
                hoja.Cell(i, 5).Value = 25.50;
                hoja.Cell(i, 6).Value = i == 3 && invalida ? 5 : 50;
                hoja.Cell(i, 7).Value = 5;
            }
            using var buffer = new MemoryStream();
            libro.SaveAs(buffer);
            using var form = new MultipartFormDataContent();
            form.Add(new ByteArrayContent(buffer.ToArray()), "archivo", "prueba.xlsx");
            return await http.PostAsync("productos/importar", form);
        }
        (await Enviar(true)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await using var db = api.Base();
        (await db.Set<Producto>().CountAsync()).Should().Be(15);
        (await Leer(await Enviar()))["importados"]!.GetValue<int>().Should().Be(2);
        (await db.Set<Producto>().CountAsync()).Should().Be(17);
        (await Enviar()).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Aislamiento_NoPermiteLeerNiRestaurarUnProductoAjeno()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var id = Guid.NewGuid();
        await using var db = api.Base(id);
        db.Add(new Usuario { Id = id, Nombre = "Otro", Correo = "otro@example.com", PasswordHash = "prueba" });
        var categoria = new Categoria { Nombre = "Mouses" };
        db.Add(categoria);
        var ajeno = new Producto { Sku = "MOU-ATK-PH", Nombre = "Mouse privado", Precio = 90, CategoriaId = categoria.Id, StockInicial = 8 };
        db.Add(ajeno);
        await db.SaveChangesAsync();
        (await http.GetAsync($"productos/{ajeno.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await http.PatchAsync($"productos/{ajeno.Id}/archivar", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var visibles = await Leer(await http.GetAsync("productos?search=MOU-ATK-PH"));
        visibles["totalItems"]!.GetValue<int>().Should().Be(1);
        ajeno.Estado = EstadoRegistro.Archivado;
        await db.SaveChangesAsync();
        (await http.PatchAsync($"productos/{ajeno.Id}/restaurar", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
