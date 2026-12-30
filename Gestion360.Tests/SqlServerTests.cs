using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Gestion360.Application;
using Gestion360.Domain;
using Gestion360.Infrastructure.Persistencia;
using Gestion360.Tests.DatosPrueba;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace Gestion360.Tests;

internal sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("GESTION360_TEST_SQLSERVER") != "1")
            Skip = "Activa GESTION360_TEST_SQLSERVER=1 con Docker para ejecutar SQL Server 2022.";
    }
}

public sealed class SqlServerTests
{
    private sealed class Servidor(string conexion) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Gestion360", conexion);
            builder.UseSetting("Hangfire:Activo", "false");
            builder.UseSetting("Logs:Archivo", "false");
        }
    }

    [SqlServerFact]
    [Trait("Motor", "SqlServer")]
    public async Task SqlServer_InstalacionLimpiaYDosTitularesIndependientes()
    {
        await using var sql = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
        await sql.StartAsync();
        var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Gestion360-Limpia.sql"));
        // Solo se ejecuta sobre el contenedor de esta prueba. USE debe persistir entre lotes.
        await using (var servidor = new SqlConnection(sql.GetConnectionString()))
        {
            await servidor.OpenAsync();
            foreach (var lote in Regex.Split(script, @"(?im)^[ \t]*GO[ \t]*\r?$").Where(s => !string.IsNullOrWhiteSpace(s)))
            {
                using var comando = new SqlCommand(lote, servidor) { CommandTimeout = 90 };
                await comando.ExecuteNonQueryAsync();
            }
        }
        var conexion = new SqlConnectionStringBuilder(sql.GetConnectionString()) { InitialCatalog = "Gestion360" };
        await using var api = new Servidor(conexion.ConnectionString);
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GestionDbContext>();
        (await db.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
        (await db.Set<Usuario>().IgnoreQueryFilters().AnyAsync()).Should().BeFalse();
        await MultiusuarioTests.ComprobarAislamiento(api);
        (await db.Set<Usuario>().IgnoreQueryFilters().CountAsync()).Should().Be(2);
    }

    [SqlServerFact]
    [Trait("Motor", "SqlServer")]
    public async Task SqlServer_MigraCargaDatosCompruebaVersionYRevierteUnaVenta()
    {
        await using var sql = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
        await sql.StartAsync();
        var conexion = new SqlConnectionStringBuilder(sql.GetConnectionString()) { InitialCatalog = "Gestion360Pruebas" }.ConnectionString;
        await using var api = new Servidor(conexion);
        using var http = api.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("http://localhost/api/v1/") });
        await using var scope = api.Services.CreateAsyncScope();
        var opciones = scope.ServiceProvider.GetRequiredService<DbContextOptions<GestionDbContext>>();
        await using var db = new GestionDbContext(opciones, new UsuarioActual(DatosDemo.AdministradorId), TimeProvider.System);
        await db.Database.MigrateAsync();
        (await DatosDemo.CargarAsync(opciones, TimeProvider.System)).Should().BeTrue();
        (await DatosDemo.CargarAsync(opciones, TimeProvider.System)).Should().BeFalse();
        (await db.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
        await ApiPruebas.Entrar(http);
        (await http.GetAsync("/health")).EnsureSuccessStatusCode();
        var producto = await db.Set<Producto>().AsNoTracking().FirstAsync(x => x.Sku == "MOU-ATK-PH");
        producto.RowVersion.Should().HaveCount(8);
        var cuenta = await db.Set<Cuenta>().AsNoTracking().SingleAsync(c => c.Nombre == "Caja tienda");
        var venta = await ComercioTests.Leer(await http.PostAsJsonAsync("ventas", new
        {
            items = new[] { new { productoId = producto.Id, cantidad = 1 } },
            metodo = "Efectivo",
            montoRecibido = 500,
            cuentaId = cuenta.Id
        }));
        async Task<Producto> LeerProducto() => await db.Set<Producto>().AsNoTracking().SingleAsync(x => x.Id == producto.Id);
        (await LeerProducto()).Stock.Should().Be(producto.Stock - 1);
        (await LeerProducto()).RowVersion.Should().NotEqual(producto.RowVersion);
        var ruta = $"ventas/{venta["id"]}/anular";
        (await http.PostAsync(ruta, null)).EnsureSuccessStatusCode();
        (await http.PostAsync(ruta, null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await LeerProducto()).Stock.Should().Be(producto.Stock);
        (await db.Set<Cuenta>().AsNoTracking().SingleAsync(c => c.Id == cuenta.Id)).Saldo.Should().Be(cuenta.Saldo);
        var datos = await ComercioTests.Leer(await http.GetAsync($"cuentas/{cuenta.Id}"));
        datos["nombre"] = "Caja principal";
        (await http.PutAsJsonAsync($"cuentas/{cuenta.Id}", datos)).EnsureSuccessStatusCode();
        (await http.PutAsJsonAsync($"cuentas/{cuenta.Id}", datos)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await http.GetAsync("reportes/financiero/exportar")).EnsureSuccessStatusCode();
    }
}
