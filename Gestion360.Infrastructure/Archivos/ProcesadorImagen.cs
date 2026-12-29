using Gestion360.Application;
using Gestion360.Application.Archivos;
using Gestion360.Domain;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace Gestion360.Infrastructure.Archivos;

public sealed class ProcesadorImagen : IProcesadorImagen
{
    private static ErrorApi Invalida() => ErrorApi.CampoInvalido("archivo", "Selecciona una imagen PNG, JPEG o WebP válida.");

    public async Task<IReadOnlyList<ImagenWebp>> Procesar(Stream stream, TipoArchivo tipo, CancellationToken ct)
    {
        try
        {
            using var datos = new MemoryStream();
            await stream.CopyToAsync(datos, ct);
            datos.Position = 0;
            var info = await Image.IdentifyAsync(datos, ct);
            if (info.Metadata.DecodedImageFormat?.Name is not ("PNG" or "JPEG" or "Webp")) throw Invalida();
            if ((long)info.Width * info.Height > 24_000_000 || info.Width > 12000 || info.Height > 12000)
                throw ErrorApi.CampoInvalido("archivo", "La imagen supera los 24 megapíxeles o 12000 píxeles por lado.");
            datos.Position = 0;
            using var imagen = await Image.LoadAsync(new DecoderOptions { MaxFrames = 1 }, datos, ct);
            imagen.Mutate(x => x.AutoOrient());
            int[] lados = tipo switch
            {
                TipoArchivo.Producto => [1600, 600, 150],
                TipoArchivo.Avatar => [600],
                _ => [1600]
            };
            var resultados = new List<ImagenWebp>();
            foreach (var lado in lados)
            {
                var recortar = tipo == TipoArchivo.Avatar || lado == 150;
                var limite = recortar ? lado : Math.Min(lado, Math.Max(imagen.Width, imagen.Height));
                using var copia = imagen.Clone(x => x.Resize(new ResizeOptions
                {
                    Size = new Size(limite, limite),
                    Mode = recortar ? ResizeMode.Crop : ResizeMode.Max,
                    Position = AnchorPositionMode.Center
                }));
                using var salida = new MemoryStream();
                await copia.SaveAsWebpAsync(salida, new WebpEncoder { Quality = 82, SkipMetadata = true }, ct);
                resultados.Add(new ImagenWebp(salida.ToArray(), copia.Width, copia.Height));
            }
            return resultados;
        }
        catch (Exception ex) when (ex is InvalidImageContentException or UnknownImageFormatException or
            NotSupportedException or ArgumentException or EndOfStreamException)
        {
            throw Invalida();
        }
    }
}
