using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Gestion360.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gestion360.Tests;

public sealed class ConfiguracionTests
{
    [Fact]
    public async Task Autorizacion_SoloLasSeisOperacionesDeAccesoSonPublicas()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar(conEjemplos: false);
        var acciones = api.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>().Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() != null)
            .ToList();
        acciones.Should().HaveCount(248);
        var publicas = acciones.Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() != null).ToList();
        publicas.Select(e => e.RoutePattern.RawText).Should().BeEquivalentTo(
            "api/v1/auth/login", "api/v1/auth/refresh", "api/v1/auth/logout", "api/v1/auth/forgot-password",
            "api/v1/auth/verify-code", "api/v1/auth/reset-password");
        foreach (var privada in acciones.Except(publicas))
            privada.Metadata.GetOrderedMetadata<IAuthorizeData>().Should().Contain(
                regla => regla.Roles == "Administrador", privada.RoutePattern.RawText!);
    }

    [Fact]
    public async Task PerfilNegocioYEspacios_ValidanRucYVersiones()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var perfil = (await http.GetFromJsonAsync<JsonObject>("perfil"))!;
        perfil.ContainsKey("passwordHash").Should().BeFalse();
        var edicion = new { nombre = "Jesús Rivera Díaz", correo = perfil["correo"], rowVersion = perfil["rowVersion"] };
        (await http.PutAsJsonAsync("perfil", edicion)).EnsureSuccessStatusCode();
        (await http.PutAsJsonAsync("perfil", edicion)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var prefs = new { espacioInicial = "Personal", rowVersion = perfil["preferencias"]!["rowVersion"] };
        (await http.PutAsJsonAsync("perfil/preferencias", prefs)).EnsureSuccessStatusCode();
        var actualizado = (await http.GetFromJsonAsync<JsonObject>("perfil"))!;
        actualizado["preferencias"]!["espacioInicial"]!.GetValue<string>().Should().Be("Personal");

        var negocio = (await http.GetFromJsonAsync<JsonObject>("negocio"))!;
        var version = negocio["rowVersion"];
        var error = await http.PutAsJsonAsync("negocio", new { nombre = "NeoGear", ruc = "1234", rowVersion = version });
        error.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        error.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        (await error.Content.ReadFromJsonAsync<JsonObject>())!["errors"]!["ruc"].Should().NotBeNull();
        (await http.PutAsJsonAsync("negocio", new { nombre = "NeoGear", rowVersion = version })).EnsureSuccessStatusCode();
        (await http.GetFromJsonAsync<JsonObject>("negocio/setup-status"))!["completo"]!.GetValue<bool>().Should().BeTrue();
        var espacios = (await http.GetFromJsonAsync<JsonObject>("espacios/resumen"))!;
        espacios["negocio"]!["pedidosPendientes"]!.GetValue<int>().Should().Be(8);
        espacios["personal"]!["ingresosMes"]!.GetValue<decimal>().Should().Be(3600);
    }

    [Fact]
    public async Task Negocio_OmitirConservaElRucYEnviarNuloOVacioLoRetira()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var negocio = await ComercioTests.Leer(await http.GetAsync("negocio"));
        var nombre = "Tienda";
        var inicial = negocio["ruc"]!.ToString();
        negocio = await ComercioTests.Leer(await http.PutAsJsonAsync("negocio", new { nombre, rowVersion = negocio["rowVersion"] }));
        negocio["ruc"]!.ToString().Should().Be(inicial);
        foreach (var ruc in new string?[] { null, " 20123456789 ", "", "   " })
        {
            negocio = await ComercioTests.Leer(await http.PutAsJsonAsync("negocio", new { nombre, ruc, rowVersion = negocio["rowVersion"] }));
            (negocio["ruc"]?.ToString()).Should().Be(string.IsNullOrWhiteSpace(ruc) ? null : ruc.Trim());
            negocio["pasoCompletado"]!.GetValue<int>().Should().Be(3);
        }
        (await ComercioTests.Leer(await http.GetAsync("negocio")))["ruc"].Should().BeNull();
    }

    [Fact]
    public async Task Asistente_SinRucSoloAvanzaUnPasoALaVez()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        var id = Guid.NewGuid();
        await using var db = api.Base(id);
        var administrador = new Usuario { Id = id, Nombre = "Ana", Correo = "ana@example.com", PasswordHash = "" };
        administrador.PasswordHash = new Microsoft.AspNetCore.Identity.PasswordHasher<Usuario>().HashPassword(administrador, "Pruebas123");
        db.Add(administrador);
        await db.SaveChangesAsync();
        var acceso = await http.PostAsJsonAsync("auth/login", new { administrador.Correo, password = "Pruebas123" });
        var jwt = (await acceso.Content.ReadFromJsonAsync<JsonObject>())!["accessToken"]!.GetValue<string>();
        http.DefaultRequestHeaders.Authorization = new("Bearer", jwt);
        (await http.GetAsync("negocio")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await http.PutAsJsonAsync("negocio", new { nombre = "Tienda", pasoCompletado = 3 })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        for (int paso = 1; paso <= 3; paso++)
        {
            var estado = (await http.GetFromJsonAsync<JsonObject>("negocio/setup-status"))!;
            estado["siguientePaso"]!.GetValue<int>().Should().Be(paso);
            var cambios = new { nombre = "Tienda", pasoCompletado = paso, rowVersion = estado["rowVersion"] };
            (await http.PutAsJsonAsync("negocio", cambios)).EnsureSuccessStatusCode();
        }
        (await http.GetFromJsonAsync<JsonObject>("negocio/setup-status"))!["completo"]!.GetValue<bool>().Should().BeTrue();
    }

    [Fact]
    public async Task Notificaciones_FiltrosLecturaArchivadoYPreferencias()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        var ruta = "notificaciones?espacio=Negocio&noLeidas=true&pageSize=1&sortBy=titulo&sortDir=asc&search=Reponer";
        var pagina = (await http.GetFromJsonAsync<JsonObject>(ruta))!;
        pagina["items"]!.AsArray().Should().HaveCount(1);
        var id = pagina["items"]![0]!["id"]!.GetValue<Guid>();
        (await http.PatchAsync($"notificaciones/{id}/leer", null)).EnsureSuccessStatusCode();
        (await http.DeleteAsync($"notificaciones/{id}")).EnsureSuccessStatusCode();
        (await http.PatchAsync("notificaciones/leer-todas?espacio=Negocio", null)).EnsureSuccessStatusCode();
        (await http.GetFromJsonAsync<JsonObject>(ruta))!["totalItems"]!.GetValue<int>().Should().Be(0);
        (await http.GetAsync("notificaciones?pageSize=0")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var prefs = (await http.GetFromJsonAsync<JsonObject>("notificaciones/preferencias"))!;
        prefs["stock"] = false;
        (await http.PutAsJsonAsync("notificaciones/preferencias", prefs)).EnsureSuccessStatusCode();
        (await http.GetFromJsonAsync<JsonObject>("notificaciones/preferencias"))!["stock"]!.GetValue<bool>().Should().BeFalse();
        await using var db = api.Base();
        (await db.Set<Notificacion>().IgnoreQueryFilters(["ArchivoLogico"]).SingleAsync(n => n.Id == id))
            .Estado.Should().Be(EstadoRegistro.Archivado);
    }

    [Fact]
    public async Task OpenApi_DocumentaRutasOperacionesYSeguridad()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        (await http.GetAsync("/health")).EnsureSuccessStatusCode();
        (await http.GetAsync("/docs")).EnsureSuccessStatusCode();
        var doc = (await http.GetFromJsonAsync<JsonObject>("/swagger/v1/swagger.json"))!;
        var operaciones = doc["paths"]!.AsObject().SelectMany(p => p.Value!.AsObject()).Select(p => p.Value!).ToList();
        operaciones.Should().HaveCount(248);
        operaciones.Select(o => o["operationId"]!.GetValue<string>()).Should().OnlyHaveUniqueItems();
        operaciones.All(o => o["summary"] != null).Should().BeTrue();
        foreach (var op in operaciones)
        {
            if (op["requestBody"]?["content"]?["application/json"] is { } entrada)
                entrada["example"].Should().NotBeNull(op["operationId"]!.ToString());
            if (op["responses"]?["200"]?["content"]?["application/json"] is { } respuesta)
                respuesta["example"].Should().NotBeNull(op["operationId"]!.ToString());
        }
        var schemas = doc["components"]!["schemas"]!;
        foreach (var nombre in new[] { "DatosProveedor", "ProveedorDto", "GuardarNegocio", "NegocioDto" })
        {
            var esquema = schemas[nombre]!;
            esquema["properties"]!["ruc"]!["nullable"]!.GetValue<bool>().Should().BeTrue();
            esquema["required"]!.AsArray().Select(x => x!.ToString()).Should().NotContain("ruc");
        }
        schemas["DatosProducto"]!["required"]!.AsArray().Select(x => x!.ToString()).Should().NotContain("estado");
        schemas["MovimientoDto"]!["properties"]!["tipoTransferencia"]!["nullable"]!.GetValue<bool>().Should().BeTrue();
        doc["components"]!["securitySchemes"]!["Bearer"]!["scheme"]!.GetValue<string>().Should().Be("bearer");
        doc["paths"]!["/api/v1/auth/login"]!["post"]!["security"]!.AsArray().Count.Should().Be(0);
    }
}
