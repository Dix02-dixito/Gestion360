using FluentValidation;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;

namespace Gestion360.Application.Archivos;

public interface IFileStorage
{
    Task Guardar(string clave, ReadOnlyMemory<byte> contenido, string contentType, CancellationToken ct);
    Task<Stream> Abrir(string clave, CancellationToken ct);
    Task Eliminar(string clave, CancellationToken ct);
}

public sealed record ImagenWebp(byte[] Bytes, int Ancho, int Alto);
public interface IProcesadorImagen
{
    Task<IReadOnlyList<ImagenWebp>> Procesar(Stream stream, TipoArchivo tipo, CancellationToken ct);
}

public sealed record SubirImagen(Stream Contenido, string Nombre, long Bytes, TipoArchivo Tipo, Guid? ProductoId = null)
    : IRequest<ImagenDto>;
public sealed record ArchivoDto(Guid Id, string Url, int Ancho, int Alto, long Bytes);
public sealed record ImagenDto(Guid Id, ArchivoDto Original, ArchivoDto? Mediana, ArchivoDto? Miniatura, bool Principal);
public sealed record DescargarArchivo(Guid Id) : IRequest<ContenidoArchivo>;
public sealed record ContenidoArchivo(Stream Contenido, string ContentType);
public sealed record FiltrosGaleria
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string? Search { get; init; }
    public string SortBy { get; init; } = "principal";
    public string SortDir { get; init; } = "desc";
}

public sealed record ListarImagenes(Guid ProductoId, FiltrosGaleria Filtros) : IRequest<Pagina<ImagenDto>>;

public sealed class GaleriaValidador : AbstractValidator<ListarImagenes>
{
    public GaleriaValidador()
    {
        RuleFor(x => x.Filtros.Page).InclusiveBetween(1, 10000000).OverridePropertyName("page");
        RuleFor(x => x.Filtros.PageSize).InclusiveBetween(1, 100).OverridePropertyName("pageSize");
        RuleFor(x => x.Filtros.Search).MaximumLength(240).OverridePropertyName("search");
        RuleFor(x => x.Filtros.SortBy).Must(s => s is "createdAt" or "principal")
            .WithMessage("Ordena por createdAt o principal.").OverridePropertyName("sortBy");
        RuleFor(x => x.Filtros.SortDir).Must(s => s is "asc" or "desc")
            .WithMessage("Usa asc o desc.").OverridePropertyName("sortDir");
    }
}

public sealed record ImagenPrincipal(Guid ProductoId, Guid ImagenId) : IRequest;
public sealed record EliminarImagen(Guid ProductoId, Guid ImagenId) : IRequest;
