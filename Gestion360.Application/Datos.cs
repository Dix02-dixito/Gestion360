using Gestion360.Domain;

namespace Gestion360.Application;

public interface IDatos : IAsyncDisposable
{
    IQueryable<T> Consultar<T>() where T : Entidad;
    IQueryable<T> ConArchivados<T>() where T : RegistroUsuario;
    IQueryable<T> Leer<T>(bool conArchivados = false) where T : RegistroUsuario;
    Task<T?> Primero<T>(IQueryable<T> consulta, CancellationToken ct);
    Task<List<T>> Listar<T>(IQueryable<T> consulta, CancellationToken ct);
    Task<int> Contar<T>(IQueryable<T> consulta, CancellationToken ct);
    Task<decimal> Sumar(IQueryable<decimal> consulta, CancellationToken ct);
    void Agregar(Entidad entidad);
    void MarcarCambio(Entidad entidad);
    Task Guardar(CancellationToken ct);
    Task EnTransaccion(Func<Task> operacion, CancellationToken ct);
}

public static class Lectura
{
    public static async Task<T> Exigir<T>(this IDatos db, IQueryable<T> consulta, CancellationToken ct)
        where T : Entidad => await db.Primero(consulta, ct) ?? throw ErrorApi.NoExiste();

    public static void VerificarVersion(this Entidad entidad, byte[]? rowVersion)
    {
        if (rowVersion is not { Length: > 0 })
            throw ErrorApi.CampoInvalido("rowVersion", "Indica la versión recibida al consultar el registro.");
        if (!entidad.RowVersion.SequenceEqual(rowVersion)) throw ErrorApi.Conflicto();
    }
}

public sealed class ErrorApi(int estado, string mensaje, string? campo = null, int? intentosRestantes = null)
    : Exception(mensaje)
{
    public int Estado { get; } = estado;
    public string? Campo { get; } = campo;
    public int? IntentosRestantes { get; } = intentosRestantes;
    public static ErrorApi CampoInvalido(string campo, string mensaje) => new(400, mensaje, campo);
    public static ErrorApi NoExiste() => new(404, "No se encontró el registro.");
    public static ErrorApi Conflicto() => new(409, "El registro cambió. Actualiza los datos antes de continuar.");
}
