using System.Data;
using FluentValidation;
using Gestion360.Application;
using Gestion360.Application.Acceso;
using Gestion360.Domain;
using Microsoft.EntityFrameworkCore;

namespace Gestion360.Infrastructure.Persistencia;

/// <summary>Operaciones locales de administración. Nunca se exponen como endpoints públicos.</summary>
public sealed class Administradores(DbContextOptions<GestionDbContext> opciones, TimeProvider reloj, ISeguridad seguridad)
{
    private static readonly Guid IdDemostracion = Guid.Parse("30cd8d95-4280-400b-9913-5e528515e360");

    public async Task<Guid> Crear(string nombre, string correo, string clave, CancellationToken ct)
    {
        nombre = nombre.Trim();
        correo = correo.Trim().ToLowerInvariant();
        if (nombre.Length is < 1 or > 240)
            throw new ArgumentException("El nombre debe tener de 1 a 240 caracteres.");
        var email = new InlineValidator<string>();
        email.RuleFor(x => x).ValidarCorreo();
        var password = new InlineValidator<string>();
        password.RuleFor(x => x).ValidarClave();
        if (!email.Validate(correo).IsValid) throw new ArgumentException("Correo no válido.");
        if (!password.Validate(clave).IsValid)
            throw new ArgumentException("Usa de 8 a 128 caracteres con letras y números.");

        var usuario = new Usuario { Nombre = nombre, Correo = correo, PasswordHash = string.Empty };
        usuario.PasswordHash = seguridad.Proteger(usuario, clave);
        await using var db = new GestionDbContext(opciones, new UsuarioActual(usuario.Id), reloj);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (await db.Set<Usuario>().IgnoreQueryFilters().AnyAsync(x => x.Correo == correo, ct))
            throw new ArgumentException("El correo ya está registrado. No se modificó la cuenta existente.");
        db.Add(usuario);
        db.Add(new Preferencias());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return usuario.Id;
    }

    public async Task<bool> RetirarDemostracion(CancellationToken ct)
    {
        await using var db = new GestionDbContext(opciones, new UsuarioActual(IdDemostracion), reloj);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var demo = await db.Set<Usuario>().SingleOrDefaultAsync(ct);
        if (demo is null) return false;
        if (demo.Correo != "jesus.rivera@neogear.pe" ||
            !await db.Set<Negocio>().AnyAsync(n => n.Nombre == "NeoGear Perú" && n.Ruc == "20601234565", ct))
            throw new ArgumentException("El perfil de demostración fue personalizado. No se realizó ningún cambio.");
        // Conserva el historial bajo el propietario original y revoca sus sesiones.
        demo.Estado = EstadoRegistro.Archivado;
        demo.PasswordHash = seguridad.Proteger(demo, Guid.NewGuid().ToString("N"));
        demo.Correo = $"{demo.Id:N}@archivado.invalid";
        var ahora = reloj.GetUtcNow().UtcDateTime;
        foreach (var sesion in await db.Set<RefreshToken>().Where(x => x.RevocadoEn == null).ToListAsync(ct))
            sesion.RevocadoEn = ahora;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
