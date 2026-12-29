using Gestion360.Application.Exportaciones;
using FluentValidation;
using Gestion360.Domain;
using MediatR;

namespace Gestion360.Application.Configuracion;

public sealed record Pagina<T>(List<T> Items, int Page, int PageSize, int TotalItems, int TotalPages) : IPaginaInforme<T>;
public sealed record NotificacionDto(Guid Id, TipoNotificacion Tipo, string Titulo, string Detalle, Espacio Espacio,
    string Ruta, DateTime CreatedAt, DateTime? LeidaEn, byte[] RowVersion);
public sealed record ListarNotificaciones : IRequest<Pagina<NotificacionDto>>
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string? Search { get; init; }
    public string SortBy { get; init; } = "createdAt";
    public string SortDir { get; init; } = "desc";
    public bool? NoLeidas { get; init; }
    public Espacio? Espacio { get; init; }
}
public sealed record LeerNotificacion(Guid Id) : IRequest;
public sealed record LeerTodas(Espacio? Espacio) : IRequest;
public sealed record EliminarNotificacion(Guid Id) : IRequest;

public sealed class ListarValidador : AbstractValidator<ListarNotificaciones>
{
    public ListarValidador()
    {
        RuleFor(x => x.Page).InclusiveBetween(1, 10000000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Search).MaximumLength(240);
        RuleFor(x => x.SortBy).Must(s => s is "createdAt" or "titulo" or "tipo" or "espacio")
            .WithMessage("Ordena por createdAt, titulo, tipo o espacio.");
        RuleFor(x => x.SortDir).Must(s => s is "asc" or "desc").WithMessage("Usa asc o desc.");
    }
}

public sealed class Notificaciones(IDatos db, TimeProvider reloj) :
    IRequestHandler<ListarNotificaciones, Pagina<NotificacionDto>>, IRequestHandler<LeerNotificacion>,
    IRequestHandler<LeerTodas>, IRequestHandler<EliminarNotificacion>
{
    public async Task<Pagina<NotificacionDto>> Handle(ListarNotificaciones request, CancellationToken ct)
    {
        var q = db.Consultar<Notificacion>();
        if (request.Espacio != null) q = q.Where(n => n.Espacio == request.Espacio);
        if (request.NoLeidas == true) q = q.Where(n => n.LeidaEn == null);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var texto = request.Search.Trim();
            q = q.Where(n => n.Titulo.Contains(texto) || n.Detalle.Contains(texto));
        }
        var total = await db.Contar(q, ct);
        bool asc = request.SortDir == "asc";
        var orden = request.SortBy switch
        {
            "titulo" => asc ? q.OrderBy(n => n.Titulo) : q.OrderByDescending(n => n.Titulo),
            "tipo" => asc ? q.OrderBy(n => n.Tipo) : q.OrderByDescending(n => n.Tipo),
            "espacio" => asc ? q.OrderBy(n => n.Espacio) : q.OrderByDescending(n => n.Espacio),
            _ => asc ? q.OrderBy(n => n.CreatedAt) : q.OrderByDescending(n => n.CreatedAt)
        };
        var pagina = orden.ThenBy(n => n.Id).Skip((request.Page - 1) * request.PageSize).Take(request.PageSize);
        var items = await db.Listar(pagina.Select(n => new NotificacionDto(n.Id, n.Tipo, n.Titulo, n.Detalle,
            n.Espacio, n.Ruta, n.CreatedAt, n.LeidaEn, n.RowVersion)), ct);
        return new Pagina<NotificacionDto>(items, request.Page, request.PageSize, total,
            (int)Math.Ceiling((decimal)total / request.PageSize));
    }

    public async Task Handle(LeerNotificacion request, CancellationToken ct)
    {
        var mensaje = await db.Exigir(db.Consultar<Notificacion>().Where(n => n.Id == request.Id), ct);
        mensaje.LeidaEn ??= reloj.GetUtcNow().UtcDateTime;
        await db.Guardar(ct);
    }

    public async Task Handle(LeerTodas request, CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var q = db.Consultar<Notificacion>().Where(n => n.LeidaEn == null);
        if (request.Espacio != null) q = q.Where(n => n.Espacio == request.Espacio);
        foreach (var n in await db.Listar(q, ct)) n.LeidaEn = ahora;
        await db.Guardar(ct);
    }

    public async Task Handle(EliminarNotificacion request, CancellationToken ct)
    {
        var mensaje = await db.Exigir(db.Consultar<Notificacion>().Where(n => n.Id == request.Id), ct);
        mensaje.Estado = EstadoRegistro.Archivado;
        await db.Guardar(ct);
    }
}
