using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gestion360.Application;
using Gestion360.Domain;
using Gestion360.Infrastructure.Persistencia;
using Gestion360.Infrastructure.Seed;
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
