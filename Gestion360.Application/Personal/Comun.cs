using Gestion360.Application.Comercio;
using Gestion360.Domain;
using MediatR;

namespace Gestion360.Application.Personal;

internal readonly record struct MesPersonal(int Anio, int Mes)
{
    public DateTime Inicio => new(Anio, Mes, 1);
    public Intervalo Rango => new(Intervalo.Utc(Inicio), Intervalo.Utc(Inicio.AddMonths(1)));
    public int Clave => Anio * 100 + Mes;
    public MesPersonal Mover(int meses) => De(Inicio.AddMonths(meses));
    public static MesPersonal De(DateTime local) => new(local.Year, local.Month);
    public static MesPersonal Obtener(int? anio, int? mes, DateTime ahora)
    {
        var local = Intervalo.Local(ahora);
        Reglas.Exigir(anio is null or >= 2 and <= 9998, "anio", "Indica un año entre 2 y 9998.");
        Reglas.Exigir(mes is null or >= 1 and <= 12, "mes", "Indica un mes entre 1 y 12.");
        return new(anio ?? local.Year, mes ?? local.Month);
    }
    public int DiasRestantes(DateTime ahora)
    {
        var hoy = Intervalo.Local(ahora).Date;
        var desde = hoy < Inicio ? Inicio : hoy;
        return Math.Max(0, (Inicio.AddMonths(1) - desde).Days);
    }
}

internal static class ReglasPersonales
{
    public static async Task<Cuenta> CuentaPersonal(this IDatos db, Guid id, CancellationToken ct)
    {
        var cuenta = await db.Activo<Cuenta>(id, "cuentaId", ct);
        Reglas.Exigir(cuenta.Espacio == Espacio.Personal, "cuentaId", "Selecciona una cuenta del espacio personal.");
        return cuenta;
    }

    public static async Task ValidarCategoria(this IDatos db, Guid? id, TipoCategoriaPersonal tipo, CancellationToken ct)
    {
        if (id == null) return;
        var categoria = await db.Activo<CategoriaPersonal>(id.Value, "categoriaId", ct);
        Reglas.Exigir(categoria.Tipo == tipo, "categoriaId", "La categoría no corresponde al tipo de operación.");
        db.MarcarCambio(categoria);
    }

    public static void Texto(string? valor, string campo) =>
        Reglas.Exigir(!string.IsNullOrWhiteSpace(valor) && valor.Length <= 240, campo, "Indica un texto de hasta 240 caracteres.");

    public static void Estado(EstadoRegistro estado) =>
        Reglas.Exigir(estado is EstadoRegistro.Activo or EstadoRegistro.Inactivo, "estado", "Usa la operación de archivado.");

    public static DateTime? Proxima(DateTime fecha, int dia, Frecuencia frecuencia)
    {
        var local = AgendaPersonal.Siguiente(Intervalo.Local(fecha), dia, frecuencia);
        return local.HasValue ? Intervalo.Utc(local.Value) : null;
    }

    public static IQueryable<MovimientoFinanciero> Asientos(this IDatos db, Intervalo rango) =>
        db.Leer<MovimientoFinanciero>().Where(m => m.Espacio == Espacio.Personal && m.Fecha >= rango.Inicio &&
            m.Fecha < rango.Fin && m.AnuladoEn == null &&
            (m.Origen == OrigenMovimiento.IngresoPersonal || m.Origen == OrigenMovimiento.GastoPersonal));
}

public enum RecursoPersonal { Ingreso, Gasto, Categoria, Hormiga, Recordatorio, Meta }
public sealed record CambiarEstadoPersonal(RecursoPersonal Recurso, Guid Id, bool Archivar) : IRequest, ITransaccional;

public sealed class ArchivosPersonales(IDatos db, TimeProvider reloj) : IRequestHandler<CambiarEstadoPersonal>
{
    public async Task Handle(CambiarEstadoPersonal r, CancellationToken ct)
    {
        async Task<T> Obtener<T>() where T : RegistroUsuario =>
            await db.Exigir(db.ConArchivados<T>().Where(x => x.Id == r.Id), ct);
        RegistroUsuario entidad = r.Recurso switch
        {
            RecursoPersonal.Ingreso => await Obtener<IngresoPersonal>(),
            RecursoPersonal.Gasto => await Obtener<GastoPersonal>(),
            RecursoPersonal.Categoria => await Obtener<CategoriaPersonal>(),
            RecursoPersonal.Hormiga => await Obtener<GastoHormiga>(),
            RecursoPersonal.Recordatorio => await Obtener<Recordatorio>(),
            RecursoPersonal.Meta => await Obtener<MetaAhorro>(),
            _ => throw ErrorApi.NoExiste()
        };
        if ((entidad.Estado == EstadoRegistro.Archivado) == r.Archivar) return;
        if (r.Archivar && entidad is CategoriaPersonal)
            await CategoriasPersonales.ValidarBaja(db, r.Id, ct);
        if (!r.Archivar && entidad is GastoHormiga h)
            await db.ValidarCategoria(h.CategoriaPersonalId, TipoCategoriaPersonal.Gasto, ct);
        entidad.Estado = r.Archivar ? EstadoRegistro.Archivado : EstadoRegistro.Activo;
        if (entidad is IngresoPersonal or GastoPersonal)
            await LibroPersonal.Sincronizar(db, entidad, reloj.GetUtcNow().UtcDateTime, ct);
        await db.Guardar(ct);
    }
}
