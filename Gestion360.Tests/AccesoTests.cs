using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Gestion360.Application.Acceso;
using Gestion360.Domain;
using Gestion360.Infrastructure.Seed;
using Microsoft.EntityFrameworkCore;

namespace Gestion360.Tests;

public sealed class AccesoTests
{
    private const string Correo = DatosDemo.Correo;

    [Fact]
    public async Task Renovacion_RotaYDetectaElReusoSinAfectarOtraSesion()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        (await http.GetAsync("perfil")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var primera = await ApiPruebas.Entrar(http);
        var otra = await ApiPruebas.Entrar(http);
        primera.ExpiraEn.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(15), TimeSpan.FromSeconds(15));
        primera.RefreshExpiraEn.Should().BeCloseTo(DateTime.UtcNow.AddDays(7), TimeSpan.FromSeconds(15));
        await using var db = api.Base();
        (await db.Set<RefreshToken>().AnyAsync(t => t.TokenHash == primera.RefreshToken)).Should().BeFalse();
        var rotacion = await http.PostAsJsonAsync("auth/refresh", new { primera.RefreshToken });
        rotacion.EnsureSuccessStatusCode();
        var nueva = (await rotacion.Content.ReadFromJsonAsync<SesionDto>())!;
        nueva.RefreshToken.Should().NotBe(primera.RefreshToken);
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", nueva.AccessToken);
        (await http.GetAsync("perfil")).EnsureSuccessStatusCode();
        (await http.PostAsJsonAsync("auth/refresh", new { primera.RefreshToken })).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await http.GetAsync("perfil")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await http.PostAsJsonAsync("auth/refresh", new { nueva.RefreshToken })).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", otra.AccessToken);
        (await http.GetAsync("perfil")).EnsureSuccessStatusCode();
        (await http.PostAsJsonAsync("auth/logout", new { otra.RefreshToken })).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await http.GetAsync("perfil")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_CincoIntentosBloqueanLaCuentaYLimitanLaIp()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        for (var intento = 1; intento <= 5; intento++)
        {
            var respuesta = await http.PostAsJsonAsync("auth/login", new { Correo, password = "incorrecta" });
            respuesta.StatusCode.Should().Be(intento == 5 ? HttpStatusCode.Locked : HttpStatusCode.Unauthorized);
            (await respuesta.Content.ReadFromJsonAsync<JsonObject>())!["intentosRestantes"]!.GetValue<int>().Should().Be(5 - intento);
        }
        var limitado = await http.PostAsJsonAsync("auth/login", new { Correo, password = "Demo2026!" });
        limitado.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        limitado.Headers.RetryAfter.Should().NotBeNull();
        await using var db = api.Base();
        (await db.Set<Usuario>().SingleAsync()).BloqueadoHasta.Should().BeAfter(DateTime.UtcNow.AddMinutes(14));
    }

    [Fact]
    public async Task Recuperacion_TicketUnicoYRevocacionDeSesiones()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        var sesion = await ApiPruebas.Entrar(http);
        (await http.PostAsJsonAsync("auth/forgot-password", new { Correo })).StatusCode.Should().Be(HttpStatusCode.Accepted);
        api.Correo.Codigo.Should().MatchRegex("^[0-9]{6}$");
        var codigo = new { Correo, api.Correo.Codigo };
        var verificacion = await http.PostAsJsonAsync("auth/verify-code", codigo);
        verificacion.EnsureSuccessStatusCode();
        var permiso = (await verificacion.Content.ReadFromJsonAsync<VerificacionDto>())!;
        (await http.PostAsJsonAsync("auth/verify-code", codigo)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var invalida = await http.PostAsJsonAsync("auth/reset-password",
            new { Correo, permiso.TokenRestablecimiento, nuevaPassword = "sinNumeros" });
        invalida.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await invalida.Content.ReadFromJsonAsync<JsonObject>())!["errors"]!["nuevaPassword"].Should().NotBeNull();
        var cambio = new { Correo, permiso.TokenRestablecimiento, nuevaPassword = "OtraPrueba2026!" };
        (await http.PostAsJsonAsync("auth/reset-password", cambio)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await http.PostAsJsonAsync("auth/reset-password", cambio)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await http.GetAsync("perfil")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await http.PostAsJsonAsync("auth/refresh", new { sesion.RefreshToken })).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await ApiPruebas.Entrar(http, cambio.nuevaPassword);
        (await http.PutAsJsonAsync("perfil/password", new { passwordActual = cambio.nuevaPassword, nuevaPassword = "Cambio1234" }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await http.GetAsync("perfil")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await ApiPruebas.Entrar(http, "Cambio1234");
    }

    [Fact]
    public async Task Recuperacion_InvalidaElCodigoAnteriorYVenceEnDiezMinutos()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        (await http.PostAsJsonAsync("auth/forgot-password", new { Correo })).EnsureSuccessStatusCode();
        (await http.PostAsJsonAsync("auth/forgot-password", new { Correo })).EnsureSuccessStatusCode();
        await using var db = api.Base();
        (await db.Set<CodigoRecuperacion>().CountAsync(c => c.UsadoEn == null)).Should().Be(1);
        api.Reloj.Adelanto = TimeSpan.FromMinutes(11);
        (await http.PostAsJsonAsync("auth/verify-code", new { Correo, api.Correo.Codigo }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Refresh_ExpiraEnSieteDias()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        var sesion = await ApiPruebas.Entrar(http);
        api.Reloj.Adelanto = TimeSpan.FromDays(7);
        var respuesta = await http.PostAsJsonAsync("auth/refresh", new { sesion.RefreshToken });
        respuesta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task Recuperacion_FrenaSolicitudesRepetidasSinDivulgarElCodigo()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        for (int i = 0; i < 5; i++)
        {
            var respuesta = await http.PostAsJsonAsync("auth/forgot-password", new { correo = "nadie@example.com" });
            respuesta.StatusCode.Should().Be(HttpStatusCode.Accepted);
            (await respuesta.Content.ReadAsStringAsync()).Should().BeEmpty();
        }
        (await http.PostAsJsonAsync("auth/forgot-password", new { Correo })).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        api.Correo.Codigo.Should().BeNull();
    }
}
