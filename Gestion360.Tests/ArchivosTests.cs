using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Gestion360.Domain;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Gestion360.Tests;

public sealed class ArchivosTests
{
    private static async Task<HttpResponseMessage> Subir(HttpClient cliente, string url, byte[] bytes)
    {
        using var contenido = new MultipartFormDataContent();
        contenido.Add(new ByteArrayContent(bytes), "archivo", "tienda.png");
        return await cliente.PostAsync(url, contenido);
    }

    [Fact]
    public async Task Imagenes_RechazanArchivosFalsosYGeneranVariantesPrivadas()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        (await Subir(http, "perfil/avatar", [1, 2, 3])).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Subir(http, "negocio/logo", new byte[5242881])).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var imagen = new Image<Rgba32>(1800, 900, Color.Red);
        using var datos = new MemoryStream();
        await imagen.SaveAsPngAsync(datos);
        var avatar = await Subir(http, "perfil/avatar", datos.ToArray());
        avatar.EnsureSuccessStatusCode();
        var foto = (await avatar.Content.ReadFromJsonAsync<JsonObject>())!["original"]!;
        foto["ancho"]!.GetValue<int>().Should().Be(600);
        foto["alto"]!.GetValue<int>().Should().Be(600);
        var rutaAvatar = foto["url"]!.GetValue<string>();
        var webp = await http.GetByteArrayAsync(rutaAvatar);
        Image.DetectFormat(webp).DefaultMimeType.Should().Be("image/webp");
        (await Subir(http, "negocio/logo", webp)).EnsureSuccessStatusCode();
        using var clienteAnonimo = api.CreateClient();
        (await clienteAnonimo.GetAsync(rutaAvatar)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await using var db = api.Base();
        var clave = (await db.Set<Archivo>().FirstAsync(a => a.Tipo == TipoArchivo.Avatar)).Clave;
        (await http.GetAsync("/uploads/" + clave)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var otro = Guid.NewGuid();
        await using var ajeno = api.Base(otro);
        ajeno.Add(new Usuario { Id = otro, Nombre = "Otro", Correo = "otro@example.com", PasswordHash = "inactivo" });
        var privado = new Archivo { NombreOriginal = "demo", Clave = clave, ContentType = "image/webp", Bytes = webp.Length };
        ajeno.Add(privado);
        await ajeno.SaveChangesAsync();
        (await http.GetAsync($"archivos/{privado.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Subir(http, "perfil/avatar", webp)).EnsureSuccessStatusCode();
        (await http.GetAsync(rutaAvatar)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Galeria_GeneraTresWebpYReasignaPrincipal()
    {
        await using var api = new ApiPruebas();
        using var http = await api.Preparar();
        await ApiPruebas.Entrar(http);
        await using var db = api.Base();
        var producto = await db.Set<Producto>().FirstAsync();
        var ruta = $"productos/{producto.Id}/imagenes";
        using var imagen = new Image<Rgba32>(1800, 900, Color.Blue);
        using var datos = new MemoryStream();
        await imagen.SaveAsJpegAsync(datos);
        var respuesta = await Subir(http, ruta, datos.ToArray());
        respuesta.EnsureSuccessStatusCode();
        var original = (await respuesta.Content.ReadFromJsonAsync<JsonObject>())!;
        original["principal"]!.GetValue<bool>().Should().BeTrue();
        foreach (var (tipo, ancho, alto) in new[] { ("original", 1600, 800), ("mediana", 600, 300), ("miniatura", 150, 150) })
        {
            var bytes = await http.GetByteArrayAsync(original[tipo]!["url"]!.GetValue<string>());
            var info = Image.Identify(bytes);
            info.Width.Should().Be(ancho);
            info.Height.Should().Be(alto);
            info.Metadata.DecodedImageFormat!.DefaultMimeType.Should().Be("image/webp");
        }
        var segunda = (await (await Subir(http, ruta, datos.ToArray())).Content.ReadFromJsonAsync<JsonObject>())!;
        var id = segunda["id"]!.GetValue<Guid>();
        (await http.PatchAsync($"{ruta}/{id}/principal", null)).EnsureSuccessStatusCode();
        var galeria = (await http.GetFromJsonAsync<JsonObject>(ruta + "?search=tienda"))!["items"]!.AsArray();
        galeria[0]!["id"]!.GetValue<Guid>().Should().Be(id);
        galeria[1]!["principal"]!.GetValue<bool>().Should().BeFalse();
        (await http.DeleteAsync($"{ruta}/{id}")).EnsureSuccessStatusCode();
        galeria = (await http.GetFromJsonAsync<JsonObject>(ruta + "?search=tienda"))!["items"]!.AsArray();
        galeria.Single()!["principal"]!.GetValue<bool>().Should().BeTrue();
        (await http.GetAsync(segunda["original"]!["url"]!.GetValue<string>())).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
