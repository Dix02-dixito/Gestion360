using System.Net.Http.Headers;
using System.Net.Http.Json;
using Gestion360.Application;
using Gestion360.Application.Acceso;
using Gestion360.Infrastructure.Persistencia;
using Gestion360.Tests.DatosPrueba;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Gestion360.Tests;

internal sealed class Buzon : ICorreo
{
    public string? Codigo { get; private set; }
    public void ComprobarConfiguracion() { }

    public Task EnviarCodigo(string correo, string codigo, CancellationToken ct)
    {
        Assert.Equal(DatosDemo.Correo, correo);
        Codigo = codigo;
        return Task.CompletedTask;
    }
}

internal sealed class RelojPrueba : TimeProvider
{
    public TimeSpan Adelanto { get; set; }
    public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow + Adelanto;
}

internal sealed class ApiPruebas : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _conexion = new("Data Source=:memory:;Foreign Keys=True");
    private readonly string _directorio = Path.Combine(Path.GetTempPath(), $"gestion360-{Guid.NewGuid():N}");
    public Buzon Correo { get; } = new();
    public RelojPrueba Reloj { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Hangfire:Activo", "false");
        builder.UseSetting("Logs:Archivo", "false");
        builder.UseSetting("ConnectionStrings:Gestion360", "Server=test;Database=Pruebas");
        builder.UseSetting("Storage:Ruta", _directorio);
        builder.ConfigureLogging(log => log.SetMinimumLevel(LogLevel.Error));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<GestionDbContext>>();
            services.AddDbContext<GestionDbContext>(o => o.UseSqlite(_conexion));
            services.AddSingleton<ICorreo>(Correo);
            services.AddSingleton<TimeProvider>(Reloj);
        });
    }

    public GestionDbContext Base(Guid? id = null) => new(
        new DbContextOptionsBuilder<GestionDbContext>().UseSqlite(_conexion).Options,
        new UsuarioActual(id ?? DatosDemo.AdministradorId), Reloj);

    public async Task<HttpClient> Preparar(bool conEjemplos = true)
    {
        await _conexion.OpenAsync();
        await using var db = Base();
        await db.Database.EnsureCreatedAsync();
        if (conEjemplos) await DatosDemo.CargarAsync(new DbContextOptionsBuilder<GestionDbContext>().UseSqlite(_conexion).Options, Reloj);
        return CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("http://localhost/api/v1/") });
    }

    public static async Task<SesionDto> Entrar(HttpClient cliente, string password = "Demo2026!")
    {
        var respuesta = await cliente.PostAsJsonAsync("auth/login", new { DatosDemo.Correo, password });
        respuesta.EnsureSuccessStatusCode();
        var sesion = await respuesta.Content.ReadFromJsonAsync<SesionDto>() ?? throw new InvalidOperationException();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.AccessToken);
        return sesion;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _conexion.DisposeAsync();
        if (Directory.Exists(_directorio)) Directory.Delete(_directorio, recursive: true);
    }
}
