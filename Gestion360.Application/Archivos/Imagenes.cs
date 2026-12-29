using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;

namespace Gestion360.Application.Archivos;

public sealed class Imagenes(IDatos db, UsuarioActual actual, IFileStorage storage, IProcesadorImagen procesador) :
    IRequestHandler<SubirImagen, ImagenDto>, IRequestHandler<DescargarArchivo, ContenidoArchivo>,
    IRequestHandler<ListarImagenes, Pagina<ImagenDto>>, IRequestHandler<ImagenPrincipal>, IRequestHandler<EliminarImagen>
{
    public const long MaximoBytes = 5 * 1024 * 1024;
    private static ArchivoDto Ver(Archivo a) =>
        new(a.Id, $"/api/v1/archivos/{a.Id}", a.Ancho!.Value, a.Alto!.Value, a.Bytes);

    public async Task<ContenidoArchivo> Handle(DescargarArchivo request, CancellationToken ct)
    {
        var archivo = await db.Exigir(db.Consultar<Archivo>()
            .Where(a => a.Id == request.Id && a.Estado == EstadoRegistro.Activo), ct);
        return new ContenidoArchivo(await storage.Abrir(archivo.Clave, ct), archivo.ContentType);
    }

    public async Task<ImagenDto> Handle(SubirImagen request, CancellationToken ct)
    {
        if (request.Bytes is <= 0 or > MaximoBytes)
            throw ErrorApi.CampoInvalido("archivo", "El archivo debe contener una imagen de hasta 5 MB.");
        var usuarioId = actual.UserId ?? throw new UnauthorizedAccessException();
        var nombre = Path.GetFileName(request.Nombre.Replace('\\', '/'));
        if (nombre.Length is 0 or > 240)
            throw ErrorApi.CampoInvalido("archivo", "El nombre del archivo no es válido.");
        var producto = request.Tipo == TipoArchivo.Producto
            ? await db.Exigir(db.Consultar<Producto>().Where(p => p.Id == request.ProductoId), ct) : null;
        var variantes = await procesador.Procesar(request.Contenido, request.Tipo, ct);
        var archivos = new List<Archivo>();
        ProductoImagen? imagen = null;
        try
        {
            foreach (var variante in variantes)
            {
                var archivo = new Archivo
                {
                    NombreOriginal = nombre,
                    Tipo = request.Tipo,
                    ContentType = "image/webp",
                    Clave = $"{usuarioId:N}/{Guid.NewGuid():N}.webp",
                    Ancho = variante.Ancho,
                    Alto = variante.Alto,
                    Bytes = variante.Bytes.Length
                };
                await storage.Guardar(archivo.Clave, variante.Bytes, archivo.ContentType, ct);
                archivos.Add(archivo);
                db.Agregar(archivo);
            }

            if (producto != null)
            {
                db.MarcarCambio(producto);
                imagen = new ProductoImagen
                {
                    ProductoId = producto.Id,
                    OriginalId = archivos[0].Id,
                    MedianaId = archivos[1].Id,
                    MiniaturaId = archivos[2].Id,
                    Principal = await db.Contar(Galeria(producto.Id), ct) == 0
                };
                db.Agregar(imagen);
            }
            else if (request.Tipo == TipoArchivo.Avatar)
            {
                var usuario = await db.Exigir(db.Consultar<Usuario>(), ct);
                if (usuario.AvatarId is Guid anterior) await Archivar([anterior], ct);
                usuario.AvatarId = archivos[0].Id;
            }
            else if (request.Tipo == TipoArchivo.Logo)
            {
                var negocio = await db.Exigir(db.Consultar<Negocio>(), ct);
                if (negocio.LogoId is Guid anterior) await Archivar([anterior], ct);
                negocio.LogoId = archivos[0].Id;
            }
            else throw ErrorApi.CampoInvalido("archivo", "Tipo de imagen no válido.");
            await db.Guardar(ct);
        }
        catch
        {
            foreach (var archivo in archivos) await storage.Eliminar(archivo.Clave, CancellationToken.None);
            throw;
        }
        return new ImagenDto(imagen?.Id ?? archivos[0].Id, Ver(archivos[0]),
            imagen == null ? null : Ver(archivos[1]), imagen == null ? null : Ver(archivos[2]), imagen?.Principal ?? true);
    }

    private IQueryable<ProductoImagen> Galeria(Guid productoId) =>
        db.Consultar<ProductoImagen>().Where(i => i.ProductoId == productoId && i.Estado == EstadoRegistro.Activo);

    private async Task Archivar(Guid[] ids, CancellationToken ct)
    {
        foreach (var archivo in await db.Listar(db.Consultar<Archivo>().Where(a => ids.Contains(a.Id)), ct))
            archivo.Estado = EstadoRegistro.Archivado;
    }

    public async Task<Pagina<ImagenDto>> Handle(ListarImagenes request, CancellationToken ct)
    {
        await db.Exigir(db.Consultar<Producto>().Where(x => x.Id == request.ProductoId), ct);
        var filtros = request.Filtros;
        var q = Galeria(request.ProductoId);
        if (!string.IsNullOrWhiteSpace(filtros.Search))
        {
            var buscar = filtros.Search.Trim();
            var coincidencias = db.Consultar<Archivo>().Where(a => a.NombreOriginal.Contains(buscar));
            q = q.Where(i => coincidencias.Any(a => i.OriginalId == a.Id));
        }
        var total = await db.Contar(q, ct);
        var asc = filtros.SortDir == "asc";
        var orden = filtros.SortBy == "principal"
            ? (asc ? q.OrderBy(i => i.Principal) : q.OrderByDescending(i => i.Principal))
            : (asc ? q.OrderBy(i => i.CreatedAt) : q.OrderByDescending(i => i.CreatedAt));
        var imagenes = await db.Listar(orden.ThenBy(i => i.Id)
            .Skip((filtros.Page - 1) * filtros.PageSize).Take(filtros.PageSize), ct);
        var ids = imagenes.SelectMany(i => new[] { i.OriginalId, i.MedianaId, i.MiniaturaId }).ToArray();
        var archivos = (await db.Listar(db.Consultar<Archivo>().Where(a => ids.Contains(a.Id)), ct))
            .ToDictionary(a => a.Id, Ver);
        var items = imagenes.Select(i => new ImagenDto(i.Id, archivos[i.OriginalId], archivos[i.MedianaId],
            archivos[i.MiniaturaId], i.Principal)).ToList();
        return new Pagina<ImagenDto>(items, filtros.Page, filtros.PageSize, total,
            (int)Math.Ceiling((decimal)total / filtros.PageSize));
    }

    public Task Handle(ImagenPrincipal request, CancellationToken ct) =>
        Modificar(request.ProductoId, request.ImagenId, false, ct);

    public Task Handle(EliminarImagen request, CancellationToken ct) =>
        Modificar(request.ProductoId, request.ImagenId, true, ct);

    private async Task Modificar(Guid productoId, Guid imagenId, bool eliminar, CancellationToken ct)
    {
        var producto = await db.Exigir(db.Consultar<Producto>().Where(p => p.Id == productoId), ct);
        var imagenes = await db.Listar(Galeria(productoId).OrderBy(i => i.CreatedAt), ct);
        var imagen = imagenes.SingleOrDefault(i => i.Id == imagenId) ?? throw ErrorApi.NoExiste();
        if (!eliminar && imagen.Principal) return;

        await db.EnTransaccion(async () =>
        {
            db.MarcarCambio(producto);
            var anterior = imagenes.SingleOrDefault(i => i.Principal);
            if (eliminar)
            {
                imagen.Estado = EstadoRegistro.Archivado;
                await Archivar([imagen.OriginalId, imagen.MedianaId, imagen.MiniaturaId], ct);
            }
            if (!eliminar || anterior == imagen)
            {
                if (anterior != null) anterior.Principal = false;
                // Liberar el índice único antes de seleccionar la nueva principal.
                await db.Guardar(ct);
                var siguiente = eliminar ? imagenes.FirstOrDefault(i => i.Id != imagenId) : imagen;
                if (siguiente != null) siguiente.Principal = true;
            }
            await db.Guardar(ct);
        }, ct);
    }
}
