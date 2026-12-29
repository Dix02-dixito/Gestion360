using System.Security.Cryptography;
using Gestion360.Domain;
using MediatR;

namespace Gestion360.Application.Acceso;

public sealed class Recuperacion(IDatosAcceso acceso, ISeguridad seguridad, TimeProvider reloj,
    ICorreo correo, IDatos actual) : IRequestHandler<SolicitarCodigo>, IRequestHandler<VerificarCodigo, VerificacionDto>,
    IRequestHandler<RestablecerPassword>, IRequestHandler<CambiarPassword>
{
    private static ErrorApi Invalido() => ErrorApi.CampoInvalido("codigo", "Código inválido, utilizado o vencido.");

    public async Task Handle(SolicitarCodigo request, CancellationToken ct)
    {
        correo.ComprobarConfiguracion();
        var direccion = Secretos.Normalizar(request.Correo);
        var id = await acceso.BuscarCorreo(direccion, ct);
        if (id == null) return;
        await using var db = acceso.Para(id.Value);
        var usuario = await db.Primero(db.Consultar<Usuario>()
            .Where(u => u.Estado == EstadoRegistro.Activo && u.Correo == direccion), ct);
        if (usuario == null) return;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        await InvalidarCodigos(db, ahora, ct);
        var codigo = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");
        var registro = new CodigoRecuperacion
        {
            CodigoHash = seguridad.Proteger(usuario, codigo),
            ExpiraEn = ahora.AddMinutes(10)
        };
        db.Agregar(registro);
        db.MarcarCambio(usuario);
        await db.Guardar(ct);
        try
        {
            await correo.EnviarCodigo(usuario.Correo, codigo, ct);
        }
        catch
        {
            registro.UsadoEn = reloj.GetUtcNow().UtcDateTime;
            await db.Guardar(CancellationToken.None);
            throw;
        }
    }

    public async Task<VerificacionDto> Handle(VerificarCodigo request, CancellationToken ct)
    {
        var id = await acceso.BuscarCorreo(Secretos.Normalizar(request.Correo), ct) ?? throw Invalido();
        await using var db = acceso.Para(id);
        var usuario = await db.Primero(db.Consultar<Usuario>().Where(u => u.Estado == EstadoRegistro.Activo), ct)
            ?? throw Invalido();
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var registro = await db.Primero(db.Consultar<CodigoRecuperacion>()
            .Where(c => c.UsadoEn == null && c.VerificadoEn == null && c.Intentos < 5 && c.ExpiraEn > ahora)
            .OrderByDescending(c => c.CreatedAt), ct) ?? throw Invalido();
        if (!seguridad.Coincide(usuario, registro.CodigoHash, request.Codigo))
        {
            if (++registro.Intentos >= 5) registro.UsadoEn = ahora;
            await db.Guardar(ct);
            throw Invalido();
        }
        var secreto = Secretos.Generar();
        registro.TokenRestablecimientoHash = Secretos.Huella(secreto);
        registro.VerificadoEn = ahora;
        await db.Guardar(ct);
        return new VerificacionDto(secreto, registro.ExpiraEn);
    }

    public async Task Handle(RestablecerPassword request, CancellationToken ct)
    {
        var error = ErrorApi.CampoInvalido("tokenRestablecimiento", "La autorización no es válida o ha vencido.");
        var id = await acceso.BuscarCorreo(Secretos.Normalizar(request.Correo), ct) ?? throw error;
        await using var db = acceso.Para(id);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var hash = Secretos.Huella(request.TokenRestablecimiento);
        var registro = await db.Primero(db.Consultar<CodigoRecuperacion>().Where(c =>
            c.TokenRestablecimientoHash == hash && c.VerificadoEn != null && c.UsadoEn == null && c.ExpiraEn > ahora), ct);
        if (registro == null) throw error;
        registro.UsadoEn = ahora;
        var usuario = await db.Exigir(db.Consultar<Usuario>().Where(u => u.Estado == EstadoRegistro.Activo), ct);
        await GuardarClave(db, usuario, request.NuevaPassword, ct);
    }

    public async Task Handle(CambiarPassword request, CancellationToken ct)
    {
        var usuario = await actual.Exigir(actual.Consultar<Usuario>(), ct);
        if (!seguridad.Coincide(usuario, usuario.PasswordHash, request.PasswordActual))
            throw ErrorApi.CampoInvalido("passwordActual", "La contraseña actual es incorrecta.");
        await GuardarClave(actual, usuario, request.NuevaPassword, ct);
    }

    internal static async Task InvalidarCodigos(IDatos db, DateTime ahora, CancellationToken ct)
    {
        var pendientes = db.Consultar<CodigoRecuperacion>().Where(c => c.UsadoEn == null);
        foreach (var codigo in await db.Listar(pendientes, ct)) codigo.UsadoEn = ahora;
    }

    private async Task GuardarClave(IDatos db, Usuario usuario, string clave, CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        usuario.PasswordHash = seguridad.Proteger(usuario, clave);
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        await InvalidarCodigos(db, ahora, ct);
        await Sesiones.Revocar(db, ahora, null, ct);
        await db.Guardar(ct);
    }
}
