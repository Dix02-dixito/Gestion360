using Gestion360.Domain;
using MediatR;

namespace Gestion360.Application.Acceso;

public interface IDatosAcceso
{
    Task<Guid?> BuscarCorreo(string correo, CancellationToken ct);
    Task<Guid?> BuscarSesion(string hash, CancellationToken ct);
    IDatos Para(Guid id);
    Task<bool> Vigente(Guid usuarioId, Guid familiaId, CancellationToken ct);
}

public interface ISeguridad
{
    string CrearJwt(Usuario usuario, Guid familia, DateTime ahora, DateTime vence);
    string Proteger(Usuario usuario, string clave);
    bool Coincide(Usuario? usuario, string hash, string clave);
}

public interface ICorreo
{
    void ComprobarConfiguracion();
    Task EnviarCodigo(string correo, string codigo, CancellationToken ct);
}

public sealed record Login(string Correo, string Password) : IRequest<SesionDto>;
public sealed record Renovar(string RefreshToken) : IRequest<SesionDto>;
public sealed record Salir(string RefreshToken) : IRequest;
public sealed record SolicitarCodigo(string Correo) : IRequest;
public sealed record VerificarCodigo(string Correo, string Codigo) : IRequest<VerificacionDto>;
public sealed record RestablecerPassword(string Correo, string TokenRestablecimiento, string NuevaPassword) : IRequest;
public sealed record CambiarPassword(string PasswordActual, string NuevaPassword) : IRequest;
public sealed record SesionDto(string AccessToken, DateTime ExpiraEn, string RefreshToken, DateTime RefreshExpiraEn);
public sealed record VerificacionDto(string TokenRestablecimiento, DateTime ExpiraEn);
