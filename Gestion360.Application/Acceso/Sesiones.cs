using System.Security.Cryptography;
using System.Text;
using Gestion360.Domain;
using MediatR;

namespace Gestion360.Application.Acceso;

internal static class Secretos
{
    public static string Generar() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public static string Huella(string valor) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(valor)));
    public static string Normalizar(string correo) => correo.Trim().ToLowerInvariant();
}

public sealed class Sesiones(IDatosAcceso acceso, ISeguridad seguridad, TimeProvider reloj) :
    IRequestHandler<Login, SesionDto>, IRequestHandler<Renovar, SesionDto>, IRequestHandler<Salir>
{
    private static ErrorApi Credenciales(int intentos) => intentos == 0
        ? new(423, "Cuenta bloqueada temporalmente. Vuelve a intentarlo en 15 minutos.", intentosRestantes: 0)
        : new(401, "Correo o contraseña incorrectos.", intentosRestantes: intentos);

    public async Task<SesionDto> Handle(Login request, CancellationToken ct)
    {
        var correo = Secretos.Normalizar(request.Correo);
        var id = await acceso.BuscarCorreo(correo, ct);
        if (id == null)
        {
            seguridad.Coincide(null, "", request.Password);
            throw Credenciales(4);
        }
        await using var db = acceso.Para(id.Value);
        var usuario = await db.Primero(db.Consultar<Usuario>()
            .Where(x => x.Estado == EstadoRegistro.Activo && x.Correo == correo), ct) ?? throw Credenciales(4);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (usuario.BloqueadoHasta > ahora) throw Credenciales(0);
        if (usuario.BloqueadoHasta != null)
        {
            usuario.BloqueadoHasta = null;
            usuario.IntentosFallidos = 0;
        }
        if (!seguridad.Coincide(usuario, usuario.PasswordHash, request.Password))
        {
            usuario.IntentosFallidos++;
            if (usuario.IntentosFallidos >= 5) usuario.BloqueadoHasta = ahora.AddMinutes(15);
            await db.Guardar(ct);
            throw Credenciales(Math.Max(0, 5 - usuario.IntentosFallidos));
        }

        usuario.IntentosFallidos = 0;
        return await Emitir(db, usuario, ahora, null, ct);
    }

    public async Task<SesionDto> Handle(Renovar request, CancellationToken ct) =>
        await ProcesarToken(request.RefreshToken, false, ct) ?? throw new ErrorApi(401, "Sesión no válida.");

    public async Task Handle(Salir request, CancellationToken ct)
    {
        await ProcesarToken(request.RefreshToken, true, ct);
    }

    private async Task<SesionDto?> ProcesarToken(string token, bool cerrar, CancellationToken ct)
    {
        var invalido = new ErrorApi(401, "La sesión caducó o fue revocada.");
        if (token is not { Length: 64 }) throw invalido;
        var hash = Secretos.Huella(token);
        var id = await acceso.BuscarSesion(hash, ct) ?? throw invalido;
        await using var db = acceso.Para(id);
        var anterior = await db.Primero(db.Consultar<RefreshToken>().Where(t => t.TokenHash == hash), ct)
            ?? throw invalido;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (cerrar || anterior.RevocadoEn != null)
        {
            // El reuso de un token rotado invalida toda la cadena de esa sesión.
            await Revocar(db, ahora, anterior.FamiliaId, ct);
            await db.Guardar(ct);
            if (cerrar) return null;
            throw invalido;
        }
        if (anterior.ExpiraEn <= ahora) throw invalido;
        var usuario = await db.Primero(db.Consultar<Usuario>().Where(u => u.Estado == EstadoRegistro.Activo), ct)
            ?? throw invalido;
        return await Emitir(db, usuario, ahora, anterior, ct);
    }

    private async Task<SesionDto> Emitir(IDatos db, Usuario usuario, DateTime ahora, RefreshToken? anterior, CancellationToken ct)
    {
        var token = Secretos.Generar();
        var nuevo = new RefreshToken
        {
            FamiliaId = anterior?.FamiliaId ?? Guid.NewGuid(),
            TokenHash = Secretos.Huella(token),
            ExpiraEn = ahora.AddDays(7)
        };
        if (anterior != null)
        {
            anterior.RevocadoEn = ahora;
            anterior.ReemplazadoPorId = nuevo.Id;
        }
        db.Agregar(nuevo);
        // Impide que un cambio concurrente de contraseña deje una sesión nueva con la clave anterior.
        db.MarcarCambio(usuario);
        var expira = ahora.AddMinutes(15);
        var jwt = seguridad.CrearJwt(usuario, nuevo.FamiliaId, ahora, expira);
        await db.Guardar(ct);
        return new SesionDto(jwt, expira, token, nuevo.ExpiraEn);
    }

    internal static async Task Revocar(IDatos db, DateTime ahora, Guid? familia, CancellationToken ct)
    {
        var consulta = db.Consultar<RefreshToken>().Where(t => t.RevocadoEn == null);
        if (familia.HasValue) consulta = consulta.Where(t => t.FamiliaId == familia.Value);
        foreach (var token in await db.Listar(consulta, ct)) token.RevocadoEn = ahora;
    }
}
