using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ClosedXML.Excel;
using FluentAssertions;
using Gestion360.Domain;
using Microsoft.EntityFrameworkCore;

namespace Gestion360.Tests;

public sealed class ExportacionesTests
{
    [Fact]
    public async Task Exportaciones_TodasLasRutasOfrecenLosTresFormatosYRespetanElContrato()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        (await http.GetAsync("perfil/backup")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await ApiPruebas.Entrar(http);
        var documento = await http.GetFromJsonAsync<JsonObject>("/swagger/v1/swagger.json");
        var rutas = documento!["paths"]!.AsObject().Where(x => x.Key.EndsWith("/exportar")).ToList();
        rutas.Should().HaveCount(50);
        await using var db = api.Base();
        var cuenta = await db.Set<Cuenta>().FirstAsync();
        var receta = await db.Set<Receta>().FirstAsync();
        var producto = await db.Set<Producto>().FirstAsync();
        foreach (var (ruta, operacion) in rutas)
        {
            var contenido = operacion!["get"]!["responses"]!["200"]!["content"]!.AsObject();
            contenido.Should().HaveCount(3);
            var id = ruta.Contains("/cuentas/") ? cuenta.Id : ruta.Contains("/recetas/") ? receta.Id : producto.Id;
            foreach (var formato in new[] { "xlsx", "csv", "pdf" })
            {
                var url = ruta.Replace("{id}", id.ToString()) + $"?formato={formato}&precio=250";
                using var respuesta = await http.GetAsync(url);
                if (!respuesta.IsSuccessStatusCode) Assert.Fail($"{url} {await respuesta.Content.ReadAsStringAsync()}");
                respuesta.Content.Headers.ContentDisposition!.FileNameStar.Should().EndWith("." + formato);
                contenido.ContainsKey(respuesta.Content.Headers.ContentType!.MediaType!).Should().BeTrue(url);
                var bytes = await respuesta.Content.ReadAsByteArrayAsync();
                if (formato == "pdf") bytes.Take(5).Should().Equal("%PDF-"u8.ToArray());
                if (formato == "xlsx") bytes.Take(2).Should().Equal("PK"u8.ToArray());
                if (formato == "csv") bytes.Take(3).Should().Equal(new byte[] { 239, 187, 191 });
            }
        }
        (await http.GetAsync("ventas/exportar?formato=txt")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await http.GetAsync("ventas/exportar?periodo=invalido")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Excel_FiltraOrdenaYConservaEstilosYFormulas()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        const string filtros = "estado=Parcial&sortBy=total&sortDir=desc";
        var original = await ComercioTests.Leer(await http.GetAsync("ventas?" + filtros));
        var datos = await http.GetByteArrayAsync("ventas/exportar?formato=xlsx&pageSize=1&" + filtros);
        using var libro = new XLWorkbook(new MemoryStream(datos));
        var hoja = libro.Worksheet(1);
        hoja.Cell(1, 1).GetString().Should().Contain("NeoGear Perú");
        hoja.Row(4).Cell(1).Style.Font.Bold.Should().BeTrue();
        hoja.AutoFilter.IsEnabled.Should().BeTrue();
        hoja.SheetView.SplitRow.Should().Be(4);
        var items = original["items"]!.AsArray();
        hoja.LastRowUsed()!.RowNumber().Should().Be(items.Count + 5);
        var col = hoja.Row(4).CellsUsed().Single(c => c.GetString() == "Total").Address.ColumnNumber;
        for (int i = 0; i < items.Count; i++)
        {
            hoja.Cell(i + 5, 1).GetString().Should().Be(items[i]!["id"]!.ToString());
            hoja.Cell(i + 5, col).GetValue<decimal>().Should().Be(items[i]!["total"]!.GetValue<decimal>());
        }
        hoja.Cell(5, col).Style.NumberFormat.Format.Should().Contain("S/");
        hoja.Cell(items.Count + 5, col).FormulaA1.Should().StartWith("SUM(");
    }

    [Fact]
    public async Task Csv_IncluyeVariasPaginasYNeutralizaFormulas()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        for (var i = 1; i <= 135; i++)
            db.Add(new Cliente { Nombre = $"=Control {i:D3}, \"Lima\"" });
        await db.SaveChangesAsync();
        var csv = await http.GetStringAsync("clientes/exportar?formato=csv&search=Control&sortBy=nombre&sortDir=desc&pageSize=1&page=2");
        var filas = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        filas.Should().HaveCount(136);
        filas[1].Should().Contain("'=Control 135, \"\"Lima\"\"");
        filas[^1].Should().Contain("'=Control 001");
    }

    [Fact]
    public async Task Libros_SeparanLasSeriesYProtegenLaCopiaPorAdministrador()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var otro = Guid.NewGuid();
        await using var ajeno = api.Base(otro);
        ajeno.AddRange(new Usuario { Id = otro, Nombre = "Privado", Correo = "ajeno@example.org", PasswordHash = "secreto" },
            new Cliente { Nombre = "Cliente ajeno" });
        await ajeno.SaveChangesAsync();
        await using var db = api.Base();
        db.Add(new Cliente { Nombre = "Cliente histórico", Estado = EstadoRegistro.Archivado });
        await db.SaveChangesAsync();
        using var copia = new XLWorkbook(new MemoryStream(await http.GetByteArrayAsync("perfil/backup")));
        copia.Worksheets.Should().HaveCount(15);
        var texto = string.Join(" ", copia.Worksheets.SelectMany(h => h.CellsUsed()).Where(c => !c.HasFormula).Select(c => c.GetString()));
        texto.Should().Contain("Cliente histórico").And.NotContain("Cliente ajeno").And.NotContain("ajeno@example.org")
            .And.NotContain("Password Hash").And.NotContain("Token Hash").And.NotContain("Demo2026!");
        foreach (var ruta in new[] { "personal/reportes", "negocio/dashboard", "reportes/financiero" })
        {
            var bytes = await http.GetByteArrayAsync($"{ruta}/exportar?formato=xlsx");
            using var libro = new XLWorkbook(new MemoryStream(bytes));
            libro.Worksheets.Count.Should().BeGreaterThan(2);
        }
    }
}
