using FluentValidation;
using Gestion360.Application.Acceso;
using Gestion360.Domain;
using MapsterMapper;
using MediatR;

namespace Gestion360.Application.Configuracion;

public sealed record PerfilDto(Guid Id, string Nombre, string Correo, string? Telefono, Rol Rol, Guid? AvatarId,
    byte[] RowVersion, PreferenciasDto Preferencias);
public sealed record PreferenciasDto(Espacio? EspacioInicial, string Idioma, string ZonaHoraria, bool Notificaciones,
    byte[]? RowVersion);
public sealed record AvisosDto(bool Notificaciones, bool Stock, bool Pedidos, bool Vencimientos, bool Presupuestos,
    bool Pagos, byte[]? RowVersion);
public sealed record VerPerfil : IRequest<PerfilDto>;
public sealed record EditarPerfil(string Nombre, string Correo, string? Telefono, byte[] RowVersion, string? PasswordActual = null)
    : IRequest<PerfilDto>;
public sealed record EditarPreferencias(Espacio? EspacioInicial, string? Idioma, string? ZonaHoraria,
    bool? Notificaciones, byte[]? RowVersion) : IRequest<PreferenciasDto>;
public sealed record VerAvisos : IRequest<AvisosDto>;
public sealed record EditarAvisos(bool Notificaciones, bool Stock, bool Pedidos, bool Vencimientos, bool Presupuestos,
    bool Pagos, byte[]? RowVersion) : IRequest<AvisosDto>;

public sealed class PerfilValidador : AbstractValidator<EditarPerfil>
{
    public PerfilValidador()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(240);
        RuleFor(x => x.Correo).ValidarCorreo();
        RuleFor(x => x.Telefono).MaximumLength(30);
        RuleFor(x => x.PasswordActual).MaximumLength(128);
    }
}

public sealed class PreferenciasValidador : AbstractValidator<EditarPreferencias>
{
    public PreferenciasValidador()
    {
        RuleFor(x => x.Idioma).Must(i => i is null or "es" or "es-PE").WithMessage("Usa es o es-PE.");
        RuleFor(x => x.ZonaHoraria).Must(z => z is null ||
            (z.Length <= 100 && TimeZoneInfo.TryFindSystemTimeZoneById(z, out _)))
            .WithMessage("Zona horaria no reconocida.");
    }
}

public sealed class Perfiles(IDatos db, IDatosAcceso acceso, ISeguridad seguridad, TimeProvider reloj, IMapper mapper) :
    IRequestHandler<VerPerfil, PerfilDto>, IRequestHandler<EditarPerfil, PerfilDto>,
    IRequestHandler<EditarPreferencias, PreferenciasDto>, IRequestHandler<VerAvisos, AvisosDto>,
    IRequestHandler<EditarAvisos, AvisosDto>
{
    private async Task<Preferencias> Obtener(CancellationToken ct, bool editar = false, byte[]? version = null)
    {
        var preferencias = await db.Primero(db.Consultar<Preferencias>(), ct);
        if (preferencias != null)
        {
            if (editar) preferencias.VerificarVersion(version);
            return preferencias;
        }
        var nuevas = new Preferencias();
        if (editar) db.Agregar(nuevas);
        return nuevas;
    }

    public async Task<PerfilDto> Handle(VerPerfil request, CancellationToken ct)
    {
        var usuario = await db.Exigir(db.Consultar<Usuario>(), ct);
        return new PerfilDto(usuario.Id, usuario.Nombre, usuario.Correo, usuario.Telefono, usuario.Rol, usuario.AvatarId,
            usuario.RowVersion, mapper.Map<PreferenciasDto>(await Obtener(ct)));
    }

    public async Task<PerfilDto> Handle(EditarPerfil request, CancellationToken ct)
    {
        var usuario = await db.Exigir(db.Consultar<Usuario>(), ct);
        usuario.VerificarVersion(request.RowVersion);
        var correo = Secretos.Normalizar(request.Correo);
        if (correo != usuario.Correo)
        {
            if (string.IsNullOrWhiteSpace(request.PasswordActual) ||
                !seguridad.Coincide(usuario, usuario.PasswordHash, request.PasswordActual))
                throw ErrorApi.CampoInvalido("passwordActual", "Confirma tu contraseña para cambiar el correo.");
            if (await acceso.BuscarCorreo(correo, ct) != null)
                throw ErrorApi.CampoInvalido("correo", "Este correo ya está registrado.");
            await Recuperacion.InvalidarCodigos(db, reloj.GetUtcNow().UtcDateTime, ct);
            usuario.Correo = correo;
        }
        usuario.Nombre = request.Nombre.Trim();
        usuario.Telefono = request.Telefono?.Trim();
        await db.Guardar(ct);
        return await Handle(new VerPerfil(), ct);
    }

    public async Task<PreferenciasDto> Handle(EditarPreferencias request, CancellationToken ct)
    {
        var p = await Obtener(ct, true, request.RowVersion);
        p.EspacioInicial = request.EspacioInicial ?? p.EspacioInicial;
        p.Idioma = request.Idioma ?? p.Idioma;
        p.ZonaHoraria = request.ZonaHoraria ?? p.ZonaHoraria;
        p.Notificaciones = request.Notificaciones ?? p.Notificaciones;
        await db.Guardar(ct);
        return mapper.Map<PreferenciasDto>(p);
    }

    public async Task<AvisosDto> Handle(VerAvisos request, CancellationToken ct) =>
        mapper.Map<AvisosDto>(await Obtener(ct));

    public async Task<AvisosDto> Handle(EditarAvisos request, CancellationToken ct)
    {
        var p = await Obtener(ct, true, request.RowVersion);
        p.Notificaciones = request.Notificaciones;
        p.Stock = request.Stock;
        p.Pedidos = request.Pedidos;
        p.Vencimientos = request.Vencimientos;
        p.Presupuestos = request.Presupuestos;
        p.Pagos = request.Pagos;
        await db.Guardar(ct);
        return mapper.Map<AvisosDto>(p);
    }
}
