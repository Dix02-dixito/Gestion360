using Gestion360.Application.Configuracion;
using Gestion360.Application.Archivos;
using Gestion360.Domain;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Gestion360.Api.Controllers;

/// <summary>Acceso privado a las imágenes y adjuntos.</summary>
[Route("api/v1/archivos")]
public sealed class ArchivosController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Descarga el contenido de un archivo activo del administrador.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<FileStreamResult>(200, "image/webp", "application/pdf")]
    public async Task<IActionResult> Descargar(Guid id, CancellationToken ct)
    {
        var archivo = await Bus.Send(new DescargarArchivo(id), ct);
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        if (archivo.ContentType == "application/pdf") return File(archivo.Contenido, archivo.ContentType, "comprobante.pdf");
        return File(archivo.Contenido, archivo.ContentType);
    }
}

/// <summary>Galería de productos.</summary>
[Route("api/v1/productos/{id:guid}/imagenes")]
public sealed class ImagenesController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Consulta la galería con su imagen principal primero.</summary>
    [HttpGet, ProducesResponseType<Pagina<ImagenDto>>(200)]
    public Task<Pagina<ImagenDto>> Listar(Guid id, [FromQuery] FiltrosGaleria filtros, CancellationToken ct) =>
        Bus.Send(new ListarImagenes(id, filtros), ct);

    /// <summary>Genera las versiones WebP de 1600, 600 y 150 píxeles.</summary>
    [HttpPost, Consumes("multipart/form-data"), RequestSizeLimit(Imagenes.MaximoBytes + 65536)]
    [ProducesResponseType<ImagenDto>(200), ProducesResponseType<ProblemDetails>(413)]
    public Task<ImagenDto> Agregar(Guid id, IFormFile archivo, CancellationToken ct) =>
        Subir(archivo, TipoArchivo.Producto, id, ct);

    /// <summary>Selecciona una sola imagen principal para el producto.</summary>
    [HttpPatch("{imagenId:guid}/principal"), ProducesResponseType(204)]
    public Task<IActionResult> Principal(Guid id, Guid imagenId, CancellationToken ct) =>
        Ejecutar(new ImagenPrincipal(id, imagenId), ct);

    /// <summary>Archiva las tres versiones y reasigna la imagen principal si corresponde.</summary>
    [HttpDelete("{imagenId:guid}"), ProducesResponseType(204)]
    public Task<IActionResult> Eliminar(Guid id, Guid imagenId, CancellationToken ct) =>
        Ejecutar(new EliminarImagen(id, imagenId), ct);
}
