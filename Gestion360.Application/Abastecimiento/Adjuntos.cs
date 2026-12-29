using Gestion360.Application.Archivos;
using Gestion360.Domain;
using MediatR;
using static Gestion360.Application.Comercio.Reglas;

namespace Gestion360.Application.Abastecimiento;

public interface IValidadorPdf
{
    void Validar(byte[] contenido);
}

public sealed record AdjuntoCompraDto(Guid Id, string Url, string ContentType, long Bytes, int? Ancho, int? Alto);
public sealed record SubirComprobante(Stream Contenido, string Nombre, long Bytes) : IRequest<AdjuntoCompraDto>;
public sealed record AdjuntarCompra(Guid Id, Stream Contenido, string Nombre, long Bytes) : IRequest<AdjuntoCompraDto>;

public sealed class Adjuntos(IDatos db, UsuarioActual actual, IFileStorage storage, IProcesadorImagen imagenes, IValidadorPdf pdf)
    : IRequestHandler<AdjuntarCompra, AdjuntoCompraDto>, IRequestHandler<SubirComprobante, AdjuntoCompraDto>
{
    public async Task<AdjuntoCompraDto> Handle(AdjuntarCompra r, CancellationToken ct)
    {
        var compra = await db.Exigir(db.Consultar<Compra>().Where(c => c.Id == r.Id), ct);
        if (compra.Situacion == EstadoCompra.Anulada) throw new ErrorApi(409, "La compra ya está anulada.");
        return await Guardar(new SubirComprobante(r.Contenido, r.Nombre, r.Bytes), compra, ct);
    }

    public Task<AdjuntoCompraDto> Handle(SubirComprobante r, CancellationToken ct) => Guardar(r, null, ct);

    private async Task<AdjuntoCompraDto> Guardar(SubirComprobante r, Compra? compra, CancellationToken ct)
    {
        var usuario = actual.UserId ?? throw new UnauthorizedAccessException();
        var nombre = Path.GetFileName(r.Nombre.Replace('\\', '/'));
        Exigir(nombre.Length is > 0 and <= 240, "archivo", "Nombre de archivo inválido.");
        Exigir(r.Bytes is > 0 and <= Imagenes.MaximoBytes, "archivo", "Selecciona un comprobante de hasta 5 MB.");
        using var stream = new MemoryStream();
        await r.Contenido.CopyToAsync(stream, ct);
        var esPdf = stream.GetBuffer().AsSpan(0, (int)stream.Length).StartsWith("%PDF-"u8);
        ImagenWebp? imagen = null;
        byte[] bytes;
        if (esPdf)
        {
            bytes = stream.ToArray();
            pdf.Validar(bytes);
        }
        else
        {
            stream.Position = 0;
            imagen = (await imagenes.Procesar(stream, TipoArchivo.Comprobante, ct)).Single();
            bytes = imagen.Bytes;
        }
        var adjunto = new Archivo
        {
            NombreOriginal = nombre,
            ContentType = esPdf ? "application/pdf" : "image/webp",
            Clave = $"{usuario:N}/{Guid.NewGuid():N}.{(esPdf ? "pdf" : "webp")}",
            Tipo = TipoArchivo.Comprobante,
            Bytes = bytes.Length,
            Ancho = imagen?.Ancho,
            Alto = imagen?.Alto
        };
        if (compra?.AdjuntoId != null)
        {
            var anterior = await db.Exigir(db.Consultar<Archivo>().Where(a => a.Id == compra.AdjuntoId), ct);
            anterior.Estado = EstadoRegistro.Archivado;
        }
        if (compra != null) compra.AdjuntoId = adjunto.Id;
        db.Agregar(adjunto);
        await storage.Guardar(adjunto.Clave, bytes, adjunto.ContentType, ct);
        try
        {
            await db.Guardar(ct);
        }
        catch
        {
            await storage.Eliminar(adjunto.Clave, CancellationToken.None);
            throw;
        }
        return new(adjunto.Id, $"/api/v1/archivos/{adjunto.Id}", adjunto.ContentType, adjunto.Bytes, adjunto.Ancho, adjunto.Alto);
    }
}
