using System.Linq.Expressions;
using Gestion360.Application.Configuracion;
using Gestion360.Domain;
using MediatR;

namespace Gestion360.Application.Comercio;

public interface ITransaccional;

internal sealed class Transaccion<T, R>(IDatos db) : IPipelineBehavior<T, R> where T : notnull
{
    public async Task<R> Handle(T request, RequestHandlerDelegate<R> next, CancellationToken ct)
    {
        if (request is not ITransaccional) return await next(ct);
        R resultado = default!;
        await db.EnTransaccion(async () => resultado = await next(ct), ct);
        return resultado;
    }
}

public record FiltrosPagina
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string? Search { get; init; }
    public string? SortBy { get; init; }
    public string? SortDir { get; init; }
    internal string Texto => Search?.Trim() ?? "";

    internal void Validar(params string[] campos)
    {
        if (Page is < 1 or > 10000000) throw ErrorApi.CampoInvalido("page", "Página inválida.");
        if (PageSize is < 1 or > 100) throw ErrorApi.CampoInvalido("pageSize", "Usa entre 1 y 100 resultados.");
        if (Search?.Length > 240) throw ErrorApi.CampoInvalido("search", "La búsqueda es demasiado larga.");
        if (SortDir is not (null or "asc" or "desc")) throw ErrorApi.CampoInvalido("sortDir", "Usa asc o desc.");
        if (SortBy != null && !campos.Contains(SortBy))
            throw ErrorApi.CampoInvalido("sortBy", $"Campos de orden admitidos: {string.Join(", ", campos)}.");
    }

    internal IOrderedQueryable<T> Orden<T, K>(IQueryable<T> q, Expression<Func<T, K>> clave, bool reciente = false) =>
        (SortDir == "desc" || (SortDir == null && reciente)) ? q.OrderByDescending(clave) : q.OrderBy(clave);

    internal IQueryable<T> Corte<T>(IOrderedQueryable<T> q) where T : Entidad =>
        q.ThenBy(x => x.Id).Skip((Page - 1) * PageSize).Take(PageSize);

    internal Pagina<T> Resultado<T>(List<T> items, int total) =>
        new(items, Page, PageSize, total, (int)Math.Ceiling((decimal)total / PageSize));

    internal Pagina<T> Paginar<T>(IEnumerable<T> orden, int total) =>
        Resultado(orden.Skip((Page - 1) * PageSize).Take(PageSize).ToList(), total);
}

public record FiltrosFecha : FiltrosPagina
{
    public DateOnly? Desde { get; init; }
    public DateOnly? Hasta { get; init; }
    public string? Periodo { get; init; }
    internal Intervalo Fechas(DateTime ahora) => Intervalo.Crear(ahora, Periodo, Desde, Hasta);
}

internal readonly record struct Intervalo(DateTime Inicio, DateTime Fin)
{
    private static readonly TimeZoneInfo Lima = TimeZoneInfo.FindSystemTimeZoneById("America/Lima");
    public static DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, Lima);
    public static DateTime Utc(DateTime local) => TimeZoneInfo.ConvertTimeToUtc(local, Lima);
    public bool Incluye(DateTime fecha) => fecha >= Inicio && fecha < Fin;

    public static Intervalo Crear(DateTime ahora, string? periodo, DateOnly? desde, DateOnly? hasta)
    {
        var hoy = Local(ahora).Date;
        var mes = new DateTime(hoy.Year, hoy.Month, 1);
        if (desde != null || hasta != null)
        {
            if (periodo != null || desde > hasta || desde?.Year is < 2 or > 9998 || hasta?.Year is < 2 or > 9998)
                throw ErrorApi.CampoInvalido("desde", "Usa un intervalo válido sin combinarlo con periodo.");
            return new(desde.HasValue ? Utc(desde.Value.ToDateTime(TimeOnly.MinValue)) : DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc),
                hasta.HasValue ? Utc(hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue)) : DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc));
        }
        return periodo switch
        {
            null => new(DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc), DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc)),
            "mes-actual" => new(Utc(mes), Utc(mes.AddMonths(1))),
            "mes-anterior" => new(Utc(mes.AddMonths(-1)), Utc(mes)),
            "ultimos-3-meses" => new(Utc(mes.AddMonths(-2)), Utc(mes.AddMonths(1))),
            "ultimos-6-meses" => new(Utc(mes.AddMonths(-5)), Utc(mes.AddMonths(1))),
            "anio" => new(Utc(new DateTime(hoy.Year, 1, 1)), Utc(new DateTime(hoy.Year + 1, 1, 1))),
            _ => throw ErrorApi.CampoInvalido("periodo", "Periodo no reconocido.")
        };
    }
}

internal static class Reglas
{
    public static void Exigir(bool condicion, string campo, string mensaje)
    {
        if (!condicion) throw ErrorApi.CampoInvalido(campo, mensaje);
    }

    public static void Importe(decimal valor, string campo, bool cero = false) =>
        Exigir(valor >= (cero ? 0 : 0.01m) && valor <= 9999999999999999.99m && valor == decimal.Round(valor, 2),
            campo, "El importe debe ser válido y tener como máximo dos decimales.");

    public static async Task<T> Activo<T>(this IDatos db, Guid id, string campo, CancellationToken ct)
        where T : RegistroUsuario => await db.Primero(db.Consultar<T>().Where(x => x.Id == id && x.Estado == EstadoRegistro.Activo), ct)
            ?? throw ErrorApi.CampoInvalido(campo, "El registro no existe o está inactivo.");

    public static async Task<Cuenta> CuentaComercial(this IDatos db, Guid? id, CancellationToken ct)
    {
        var cuenta = await db.Activo<Cuenta>(id ?? Guid.Empty, "cuentaId", ct);
        Exigir(cuenta.Espacio == Espacio.Negocio, "cuentaId", "Selecciona una cuenta del negocio.");
        return cuenta;
    }

    public static void VersionSiEnviada(this Entidad entidad, byte[]? version)
    {
        if (version != null) entidad.VerificarVersion(version);
    }

    public static void Stock(this IDatos db, Producto p, int delta, TipoMovimientoInventario tipo,
        DateTime fecha, Guid? venta = null, Guid? ajuste = null, Guid? devolucion = null,
        Guid? compra = null, Guid? lote = null, decimal? costo = null)
    {
        Exigir((long)p.Stock + delta is >= 0 and <= int.MaxValue, "cantidad", $"Stock insuficiente o fuera de rango para {p.Nombre}.");
        p.AplicarStock(delta);
        db.Agregar(new MovimientoInventario
        {
            ProductoId = p.Id,
            Fecha = fecha,
            Tipo = tipo,
            Cantidad = delta,
            StockResultante = p.Stock,
            CostoUnitario = costo ?? p.Costo,
            CompraId = compra,
            LoteId = lote,
            VentaId = venta,
            AjusteId = ajuste,
            DevolucionId = devolucion
        });
    }

    public static void Stock(this IDatos db, MateriaPrima m, decimal delta, TipoMovimientoInventario tipo,
        DateTime fecha, Guid? compra = null, Guid? lote = null, Guid? ajuste = null, decimal? costo = null)
    {
        Exigir(m.Stock + delta is >= 0 and <= 9999999999999999.99m, "cantidad", $"Stock insuficiente o fuera de rango para {m.Nombre}.");
        m.AplicarStock(delta);
        db.Agregar(new MovimientoInventario
        {
            MateriaPrimaId = m.Id,
            Fecha = fecha,
            Tipo = tipo,
            Cantidad = delta,
            StockResultante = m.Stock,
            CostoUnitario = costo ?? m.Costo,
            CompraId = compra,
            LoteId = lote,
            AjusteId = ajuste
        });
    }
}

public enum RecursoComercial { Producto, Categoria, Cliente, Pedido, Devolucion, Proveedor, MateriaPrima, Receta, Cuenta, CategoriaFinanciera }
public sealed record CambiarArchivo(RecursoComercial Recurso, Guid Id, bool Archivar) : IRequest, ITransaccional;

public sealed class ArchivosComerciales(IDatos db) : IRequestHandler<CambiarArchivo>
{
    public async Task Handle(CambiarArchivo r, CancellationToken ct)
    {
        async Task<T> Obtener<T>() where T : RegistroUsuario =>
            await db.Exigir(db.ConArchivados<T>().Where(x => x.Id == r.Id), ct);
        RegistroUsuario entidad = r.Recurso switch
        {
            RecursoComercial.Cuenta => await Obtener<Cuenta>(),
            RecursoComercial.CategoriaFinanciera => await Obtener<CategoriaFinanciera>(),
            RecursoComercial.Proveedor => await Obtener<Proveedor>(),
            RecursoComercial.MateriaPrima => await Obtener<MateriaPrima>(),
            RecursoComercial.Receta => await Obtener<Receta>(),
            RecursoComercial.Producto => await Obtener<Producto>(),
            RecursoComercial.Categoria => await Obtener<Categoria>(),
            RecursoComercial.Cliente => await Obtener<Cliente>(),
            RecursoComercial.Pedido => await Obtener<Pedido>(),
            RecursoComercial.Devolucion => await Obtener<Devolucion>(),
            _ => throw ErrorApi.NoExiste()
        };
        if ((entidad.Estado == EstadoRegistro.Archivado) == r.Archivar) return;
        if (r.Archivar)
        {
            if (entidad is Cuenta { Saldo: not 0 })
                throw new ErrorApi(409, "La cuenta debe tener saldo cero antes de archivarla.");
            if (entidad is Cuenta or CategoriaFinanciera)
                await Finanzas.LibroCaja.ValidarBaja(db, entidad, ct);
            var recetas = db.Leer<Receta>();
            var compras = db.Leer<Compra>();
            var lotes = db.Leer<LoteProduccion>().Where(l => l.Situacion == EstadoLote.EnProceso);
            if (entidad is Producto && await db.Contar(lotes.Where(x => x.ProductoId == r.Id), ct) > 0 ||
                entidad is Receta && await db.Contar(lotes.Where(x => x.RecetaId == r.Id), ct) > 0)
                throw new ErrorApi(409, "Termina primero los lotes en proceso.");
            if (entidad is MateriaPrima && await db.Contar(db.Leer<RecetaInsumo>().Where(i =>
                i.MateriaPrimaId == r.Id && recetas.Any(x => x.Id == i.RecetaId)), ct) > 0)
                throw new ErrorApi(409, "La materia prima está vinculada a una receta vigente.");
            if (entidad is Proveedor && await db.Contar(db.Leer<CuentaPorPagar>().Where(d => d.SaldoPendiente > 0 &&
                compras.Any(c => c.Id == d.CompraId && c.ProveedorId == r.Id)), ct) > 0)
                throw new ErrorApi(409, "El proveedor aún tiene deuda pendiente.");
            if (entidad is Pedido { Situacion: not (EstadoPedido.Cancelado or EstadoPedido.Entregado) })
                throw new ErrorApi(409, "Entrega o cancela el pedido antes de archivarlo.");
            if (entidad is Devolucion { PedidoId: not null, Situacion: EstadoDevolucion.Pendiente or EstadoDevolucion.EnRevision })
                throw new ErrorApi(409, "Resuelve la devolución del anticipo antes de archivarla.");
            if (entidad is Categoria && await db.Contar(db.Leer<Producto>().Where(p => p.CategoriaId == r.Id), ct) > 0)
                throw new ErrorApi(409, "La categoría tiene productos sin archivar.");
            var abiertos = db.Leer<Pedido>().Where(p => p.Situacion != EstadoPedido.Cancelado && p.Situacion != EstadoPedido.Entregado);
            if (entidad is Cliente && (await db.Contar(abiertos.Where(p => p.ClienteId == r.Id), ct) > 0 ||
                await db.Contar(db.Leer<Venta>().Where(v => v.ClienteId == r.Id && v.SaldoPendiente > 0), ct) > 0))
                throw new ErrorApi(409, "El cliente tiene deudas o pedidos abiertos.");
            if (entidad is Producto && await db.Contar(db.Leer<PedidoDetalle>().Where(d =>
                    d.ProductoId == r.Id && abiertos.Any(p => p.Id == d.PedidoId)), ct) > 0)
                throw new ErrorApi(409, "El producto tiene pedidos abiertos.");
            if (entidad is Devolucion { VentaId: Guid ventaId, Situacion: EstadoDevolucion.Pendiente or EstadoDevolucion.EnRevision })
                db.MarcarCambio(await ObtenerVenta(ventaId, ct));
        }
        else
        {
            if (entidad is Receta receta)
            {
                await db.Activo<Producto>(receta.ProductoId, "productoId", ct);
                var activos = db.Leer<MateriaPrima>().Where(x => x.Estado == EstadoRegistro.Activo);
                if (await db.Contar(db.Leer<RecetaInsumo>().Where(i => i.RecetaId == r.Id &&
                    !activos.Any(m => m.Id == i.MateriaPrimaId)), ct) > 0)
                    throw new ErrorApi(409, "Activa los insumos antes de restaurar la receta.");
            }
            if (entidad is Producto p) await db.Activo<Categoria>(p.CategoriaId, "categoriaId", ct);
            if (entidad is Devolucion { VentaId: Guid ventaId, Situacion: EstadoDevolucion.Pendiente or EstadoDevolucion.EnRevision } d)
            {
                var venta = await ObtenerVenta(ventaId, ct);
                await Devoluciones.ValidarCantidad(db, venta, d, ct);
                db.MarcarCambio(venta);
            }
        }
        entidad.Estado = r.Archivar ? EstadoRegistro.Archivado : EstadoRegistro.Activo;
        await db.Guardar(ct);
    }

    private Task<Venta> ObtenerVenta(Guid id, CancellationToken ct) => db.Exigir(db.Consultar<Venta>().Where(v => v.Id == id), ct);
}
