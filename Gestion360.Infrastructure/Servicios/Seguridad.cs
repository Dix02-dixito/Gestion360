using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Gestion360.Application.Acceso;
using Gestion360.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace Gestion360.Infrastructure.Servicios;

public sealed record OpcionesJwt(string Emisor, string Audiencia, byte[] Clave);

public sealed class Seguridad(OpcionesJwt opciones) : ISeguridad
{
    private readonly PasswordHasher<Usuario> _hasher = new();
    private static readonly Usuario Sustituto = new() { Nombre = "", Correo = "", PasswordHash = "" };
    private static readonly string HashSustituto = new PasswordHasher<Usuario>().HashPassword(Sustituto, Guid.NewGuid().ToString());

    public string Proteger(Usuario usuario, string clave) => _hasher.HashPassword(usuario, clave);

    public bool Coincide(Usuario? usuario, string hash, string clave)
    {
        var resultado = _hasher.VerifyHashedPassword(usuario ?? Sustituto, usuario == null ? HashSustituto : hash, clave);
        return usuario != null && resultado != PasswordVerificationResult.Failed;
    }

    public string CrearJwt(Usuario usuario, Guid familia, DateTime ahora, DateTime vence)
    {
        Claim[] datos =
        [
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("sid", familia.ToString()),
            new("role", usuario.Rol.ToString())
        ];
        var credencial = new SigningCredentials(new SymmetricSecurityKey(opciones.Clave), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(opciones.Emisor, opciones.Audiencia, datos, ahora, vence, credencial);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
