using Gestion360.Application;
using Gestion360.Application.Acceso;
using Gestion360.Domain;
using Microsoft.EntityFrameworkCore;

namespace Gestion360.Infrastructure.Persistencia;

public sealed class Datos(GestionDbContext db) : IDatos
{
    public IQueryable<T> Consultar<T>() where T : Entidad => db.Set<T>();
    public IQueryable<T> ConArchivados<T>() where T : RegistroUsuario =>
        db.Set<T>().IgnoreQueryFilters(["ArchivoLogico"]);
    // IgnoreQueryFilters afecta a toda la consulta compuesta. Una relación histórica no debe
    // reintroducir filas archivadas de la raíz o de otra subconsulta.
    public IQueryable<T> Leer<T>(bool conArchivados = false) where T : RegistroUsuario =>
        (conArchivados ? ConArchivados<T>() : Consultar<T>().Where(x => x.Estado != EstadoRegistro.Archivado)).AsNoTracking();
    public Task<T?> Primero<T>(IQueryable<T> consulta, CancellationToken ct) => consulta.FirstOrDefaultAsync(ct);
    public Task<List<T>> Listar<T>(IQueryable<T> consulta, CancellationToken ct) => consulta.ToListAsync(ct);
    public Task<int> Contar<T>(IQueryable<T> consulta, CancellationToken ct) => consulta.CountAsync(ct);
    public Task<decimal> Sumar(IQueryable<decimal> consulta, CancellationToken ct) => consulta.SumAsync(ct);
    public void Agregar(Entidad entidad) => db.Add(entidad);
    public void MarcarCambio(Entidad entidad) => db.Entry(entidad).Property(e => e.UpdatedAt).IsModified = true;
    public Task Guardar(CancellationToken ct) => db.SaveChangesAsync(ct);
    public ValueTask DisposeAsync() => db.DisposeAsync();

    public async Task EnTransaccion(Func<Task> operacion, CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        await operacion();
        await transaccion.CommitAsync(ct);
    }
}

// El acceso anónimo solo resuelve identificadores. Las operaciones posteriores conservan el filtro del propietario.
public sealed class DatosAcceso(DbContextOptions<GestionDbContext> opciones, TimeProvider reloj) : IDatosAcceso
{
    private GestionDbContext Abrir(Guid? id) => new(opciones, new UsuarioActual(id), reloj);

    public async Task<Guid?> BuscarCorreo(string correo, CancellationToken ct)
    {
        await using var db = Abrir(null);
        return await db.Set<Usuario>().IgnoreQueryFilters(["Usuario"])
            .Where(u => u.Estado == EstadoRegistro.Activo && u.Correo == correo)
            .Select(u => (Guid?)u.Id).SingleOrDefaultAsync(ct);
    }

    public async Task<Guid?> BuscarSesion(string hash, CancellationToken ct)
    {
        await using var db = Abrir(null);
        return await db.Set<RefreshToken>().IgnoreQueryFilters(["Usuario"])
            .Where(t => t.TokenHash == hash && t.Estado == EstadoRegistro.Activo)
            .Select(t => (Guid?)t.UserId).SingleOrDefaultAsync(ct);
    }

    public IDatos Para(Guid id) => new Datos(Abrir(id));

    public async Task<bool> Vigente(Guid usuarioId, Guid familiaId, CancellationToken ct)
    {
        await using var db = Abrir(usuarioId);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        return await db.Set<Usuario>().AnyAsync(u => u.Estado == EstadoRegistro.Activo &&
            db.Set<RefreshToken>().Any(t => t.UserId == u.Id && t.FamiliaId == familiaId &&
                t.Estado == EstadoRegistro.Activo && t.RevocadoEn == null && t.ExpiraEn > ahora), ct);
    }
}
