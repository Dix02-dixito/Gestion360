using Gestion360.Application;
using Gestion360.Application.Archivos;

namespace Gestion360.Infrastructure.Archivos;

public sealed class AlmacenLocal(string directorio) : IFileStorage
{
    private readonly string _raiz = Path.GetFullPath(directorio);

    private string Ruta(string clave)
    {
        var partes = clave.Split('/');
        if (partes.Length != 2 || !Guid.TryParseExact(partes[0], "N", out _) ||
            !Guid.TryParseExact(Path.GetFileNameWithoutExtension(partes[1]), "N", out _) ||
            Path.GetFileName(partes[1]) != partes[1] || Path.GetExtension(partes[1]) is not (".webp" or ".pdf"))
            throw ErrorApi.NoExiste();
        return Path.Combine(_raiz, partes[0], partes[1]);
    }

    public async Task Guardar(string clave, ReadOnlyMemory<byte> contenido, string contentType, CancellationToken ct)
    {
        var ruta = Ruta(clave);
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        await using var archivo = new FileStream(ruta, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
        try
        {
            await archivo.WriteAsync(contenido, ct);
            await archivo.FlushAsync(ct);
        }
        catch
        {
            await archivo.DisposeAsync();
            File.Delete(ruta);
            throw;
        }
    }

    public Task<Stream> Abrir(string clave, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var ruta = Ruta(clave);
        if (!File.Exists(ruta)) throw ErrorApi.NoExiste();
        return Task.FromResult<Stream>(new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true));
    }

    public Task Eliminar(string clave, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        File.Delete(Ruta(clave));
        return Task.CompletedTask;
    }
}
