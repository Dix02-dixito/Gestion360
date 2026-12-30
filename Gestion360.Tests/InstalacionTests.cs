using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Gestion360.Application.Acceso;
using Gestion360.Domain;
using Gestion360.Infrastructure.Persistencia;
using Gestion360.Tests.DatosPrueba;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace Gestion360.Tests;

public sealed class InstalacionTests
{
    private static void ComprobarSintaxis(string sentencia)
    {
        var parser = new TSql160Parser(initialQuotedIdentifiers: true);
        parser.Parse(new StringReader(sentencia), out var errores);
        errores.Select(e => $"Línea {e.Line}: {e.Message}").Should().BeEmpty();
    }

    [Fact]
    public void ActualizacionRucSqlServer_IncluyeLaMigracionIdempotenteDeEf()
    {
        using var db = new FabricaDiseno().CreateDbContext([]);
        var sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Gestion360-Actualizar-Ruc.sql"));
        ComprobarSintaxis(sql);
        var generado = db.GetService<IMigrator>().GenerateScript("AvisosProgramados", "RucOpcional",
            MigrationsSqlGenerationOptions.Idempotent);
        var transaccion = Regex.Replace(generado, @"\s+GO\s*\z", "");
        sql.ReplaceLineEndings().Should().Contain(transaccion.ReplaceLineEndings());
    }

    [Fact]
    public void InstalacionSqlServer_SoloInsertaElHistorialDeMigraciones()
    {
        using var db = new FabricaDiseno().CreateDbContext([]);
        var sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Gestion360-Limpia.sql"));
        ComprobarSintaxis(sql);
        var comandos = Regex.Matches(sql, @"EXEC sys\.sp_executesql N'((?:''|[^'])*)';")
            .Select(m => m.Groups[1].Value.Replace("''", "'")).ToArray();
        foreach (var comando in comandos) ComprobarSintaxis(comando);
        Regex.Matches(sql, @"(?i)\bINSERT\b").Count.Should().Be(1);
        var historial = comandos.Single(x => x.StartsWith("INSERT INTO dbo.__EFMigrationsHistory"));
        Regex.Matches(historial, @"'(\d{14}_\w+)'").Select(m => m.Groups[1].Value)
            .Should().Equal(db.Database.GetMigrations());
        foreach (var entidad in db.Model.GetEntityTypes())
            comandos.Should().Contain(c => c.StartsWith($"CREATE TABLE [{entidad.GetTableName()}]"));
    }

    [Fact]
    public async Task RetirarDemo_ProtegeUnNegocioPersonalizado()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await using var db = api.Base();
        (await db.Set<Negocio>().SingleAsync()).Nombre = "Comercio del titular";
        await db.SaveChangesAsync();
        await using var scope = api.Services.CreateAsyncScope();
        var gestion = scope.ServiceProvider.GetRequiredService<Administradores>();
        await Assert.ThrowsAsync<ArgumentException>(() => gestion.RetirarDemostracion(default));
        await ApiPruebas.Entrar(http);
        (await http.GetAsync("perfil")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task AdministradorNuevo_EntraSinDatosYConAsistentePendiente()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar(conEjemplos: false);
        await using var scope = api.Services.CreateAsyncScope();
        var gestion = scope.ServiceProvider.GetRequiredService<Administradores>();
        var correo = "titular@example.test";
        var clave = Guid.NewGuid().ToString("N") + "A5";
        await Assert.ThrowsAsync<ArgumentException>(() => gestion.Crear("Ana", correo, "debil", default));
        var id = await gestion.Crear("Ana", correo.ToUpperInvariant(), clave, default);
        await Assert.ThrowsAsync<ArgumentException>(() => gestion.Crear("Otro", correo, clave, default));
        await using var db = api.Base(id);
        (await db.Set<Usuario>().IgnoreQueryFilters().CountAsync()).Should().Be(1);
        (await db.Set<Usuario>().SingleAsync()).PasswordHash.Should().NotBe(clave);
        (await db.Set<Preferencias>().CountAsync()).Should().Be(1);
        (await db.Set<Negocio>().CountAsync()).Should().Be(0);
        (await db.Set<Cuenta>().CountAsync()).Should().Be(0);
        (await db.Set<Producto>().CountAsync()).Should().Be(0);
        (await db.Set<MovimientoFinanciero>().CountAsync()).Should().Be(0);
        var respuesta = await http.PostAsJsonAsync("auth/login", new { correo, password = clave });
        respuesta.EnsureSuccessStatusCode();
        var sesion = await respuesta.Content.ReadFromJsonAsync<SesionDto>();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);
        (await http.GetAsync("perfil")).EnsureSuccessStatusCode();
        (await http.GetStringAsync("negocio/setup-status")).Should().Contain("\"pasoCompletado\":0");
        (await http.GetStringAsync("cuentas/resumen")).Should().Contain("\"numeroCuentas\":0");
    }

    [Fact]
    public async Task RetirarDemo_RevocaSesionSinTocarOtrosPropietarios()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var scope = api.Services.CreateAsyncScope();
        var gestion = scope.ServiceProvider.GetRequiredService<Administradores>();
        var otro = await gestion.Crear("Otro", "otro@example.test", "ClaveSegura36", default);
        (await gestion.RetirarDemostracion(default)).Should().BeTrue();
        (await gestion.RetirarDemostracion(default)).Should().BeFalse();
        (await http.GetAsync("perfil")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await http.PostAsJsonAsync("auth/login", new { DatosDemo.Correo, password = "Demo2026!" }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await using var db = api.Base(otro);
        (await db.Set<Usuario>().SingleAsync()).Estado.Should().Be(EstadoRegistro.Activo);
        (await db.Set<Cuenta>().AnyAsync()).Should().BeFalse();
    }
}
