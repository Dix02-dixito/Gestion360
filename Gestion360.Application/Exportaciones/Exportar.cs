using Gestion360.Application.Comercio;
using Gestion360.Application.Finanzas;
using Gestion360.Domain;
using MediatR;
using System.Collections;

namespace Gestion360.Application.Exportaciones;

public interface IPaginaInforme
{
    int TotalPages { get; }
    IEnumerable Filas { get; }
    Type TipoFila { get; }
}

public interface IPaginaInforme<T> : IPaginaInforme
{
    List<T> Items { get; }
    IEnumerable IPaginaInforme.Filas => Items;
    Type IPaginaInforme.TipoFila => typeof(T);
}

public sealed record Fuente(string Titulo, Func<int, IBaseRequest> Consulta);
public sealed record Exportar(string Nombre, string Formato, params Fuente[] Fuentes) : IRequest<Descarga>;
public sealed record CopiaSeguridad : IRequest<Descarga>;
public sealed record InformeFinanciero(EstadoResultados Filtro, string Formato) : IRequest<Descarga>;
public sealed record Descarga(byte[] Datos, string Tipo, string Nombre);
public sealed record Seccion(string Titulo, Type Tipo, List<object> Filas, bool Resumen = false);
public sealed record Libro(string Negocio, string Nombre, DateTime FechaLocal, List<Seccion> Secciones, bool Backup = false);
public interface IGeneradorInformes
{
    byte[] Generar(Libro libro, string formato, CancellationToken ct);
}

public sealed class Informes(ISender bus, IDatos db, TimeProvider reloj, IGeneradorInformes generador) :
    IRequestHandler<Exportar, Descarga>, IRequestHandler<InformeFinanciero, Descarga>, IRequestHandler<CopiaSeguridad, Descarga>
{
    private static string Mime(string formato) => formato switch
    {
        "xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "pdf" => "application/pdf",
        "csv" => "text/csv; charset=utf-8",
        _ => throw ErrorApi.CampoInvalido("formato", "Elige xlsx, csv o pdf.")
    };

    private async Task<Descarga> Generar(string nombre, string formato, List<Seccion> secciones, CancellationToken ct, bool copia = false)
    {
        var negocio = await db.Primero(db.Leer<Negocio>().Select(n => n.Nombre), ct) ?? "Gestión360";
        var fecha = Intervalo.Local(reloj.GetUtcNow().UtcDateTime);
        var libro = new Libro(negocio, nombre, fecha, secciones, copia);
        return new(generador.Generar(libro, formato, ct), Mime(formato), $"{nombre.Replace(' ', '_')}_{fecha:yyyy-MM-dd}.{formato}");
    }

    public async Task<Descarga> Handle(Exportar r, CancellationToken ct)
    {
        var formato = r.Formato.Trim().ToLowerInvariant();
        _ = Mime(formato);
        var secciones = new List<Seccion>();
        foreach (var f in r.Fuentes)
        {
            var primera = await bus.Send(f.Consulta(1), ct) ?? throw ErrorApi.NoExiste();
            if (primera is IPaginaInforme pagina)
            {
                var filas = pagina.Filas.Cast<object>().ToList();
                for (var i = 2; i <= pagina.TotalPages; i++)
                {
                    var resto = (IPaginaInforme)(await bus.Send(f.Consulta(i), ct))!;
                    filas.AddRange(resto.Filas.Cast<object>());
                }
                secciones.Add(new(f.Titulo, pagina.TipoFila, filas));
            }
            else if (primera is List<ColumnaPedidoDto> tablero)
            {
                var filas = tablero.SelectMany(c => c.Pedidos.Items).Cast<object>().ToList();
                var paginas = tablero.Max(c => (int?)c.Pedidos.TotalPages) ?? 0;
                for (var i = 2; i <= paginas; i++)
                {
                    var columnas = (List<ColumnaPedidoDto>)(await bus.Send(f.Consulta(i), ct))!;
                    filas.AddRange(columnas.SelectMany(c => c.Pedidos.Items));
                }
                secciones.Add(new(f.Titulo, typeof(PedidoResumenDto), filas));
            }
            else secciones.Add(new(f.Titulo, primera.GetType(), [primera], true));
        }
        return await Generar(r.Nombre, formato, secciones, ct);
    }

    public Task<Descarga> Handle(InformeFinanciero r, CancellationToken ct)
    {
        var f = r.Filtro;
        var periodo = f.Periodo ?? (f.Desde == null && f.Hasta == null ? "ultimos-6-meses" : null);
        T Consulta<T>(int pagina) where T : FiltrosReporte, new() =>
            new() { Desde = f.Desde, Hasta = f.Hasta, Periodo = periodo, Page = pagina, PageSize = 100 };
        return Handle(new Exportar("Informe financiero", r.Formato,
            new Fuente("Estado de resultados", _ => f with { Periodo = periodo }),
            new Fuente("Comparativo", Consulta<ComparativoMensual>),
            new Fuente("Ventas por método", Consulta<VentasPorMetodo>),
            new Fuente("Margen mensual", Consulta<MargenMensual>),
            new Fuente("Rendimiento", Consulta<RendimientoProductos>),
            new Fuente("Recomendaciones", Consulta<Recomendaciones>)), ct);
    }

    public async Task<Descarga> Handle(CopiaSeguridad r, CancellationToken ct)
    {
        var secciones = new List<Seccion>();
        // Se proyectan únicamente datos del perfil. Sesiones y códigos de acceso se excluyen.
        var usuario = await db.Exigir(db.Consultar<Usuario>(), ct);
        var perfil = new
        {
            usuario.Id,
            usuario.Nombre,
            usuario.Correo,
            usuario.Telefono,
            usuario.Rol,
            usuario.AvatarId,
            usuario.Estado,
            usuario.CreatedAt,
            usuario.CreatedBy,
            usuario.UpdatedAt,
            usuario.UpdatedBy
        };
        secciones.Add(new("Configuración", perfil.GetType(), [perfil]));
        async Task Incluir<T>(string titulo) where T : RegistroUsuario
        {
            var registros = await db.Listar(db.Leer<T>(true).OrderBy(x => x.CreatedAt).ThenBy(x => x.Id), ct);
            secciones.Add(new(titulo, typeof(T), registros.Cast<object>().ToList()));
        }
        await Incluir<Negocio>("Configuración");
        await Incluir<Preferencias>("Configuración");
        await Incluir<Notificacion>("Notificaciones");
        await Incluir<Archivo>("Archivos e imágenes");
        await Incluir<ProductoImagen>("Archivos e imágenes");
        await Incluir<Categoria>("Catálogo");
        await Incluir<Producto>("Catálogo");
        await Incluir<MovimientoInventario>("Inventario");
        await Incluir<AjusteInventario>("Inventario");
        await Incluir<Cliente>("Clientes");
        await Incluir<Venta>("Ventas y cobros");
        await Incluir<VentaDetalle>("Ventas y cobros");
        await Incluir<Cobro>("Ventas y cobros");
        await Incluir<Devolucion>("Ventas y cobros");
        await Incluir<Pedido>("Pedidos");
        await Incluir<PedidoDetalle>("Pedidos");
        await Incluir<PedidoHistorialEstado>("Pedidos");
        await Incluir<Proveedor>("Compras");
        await Incluir<Compra>("Compras");
        await Incluir<CompraDetalle>("Compras");
        await Incluir<CuentaPorPagar>("Compras");
        await Incluir<PagoProveedor>("Compras");
        await Incluir<MateriaPrima>("Producción");
        await Incluir<Receta>("Producción");
        await Incluir<RecetaInsumo>("Producción");
        await Incluir<LoteProduccion>("Producción");
        await Incluir<Cuenta>("Cuentas y transferencias");
        await Incluir<Transferencia>("Cuentas y transferencias");
        await Incluir<CategoriaFinanciera>("Caja");
        await Incluir<MovimientoFinanciero>("Caja");
        await Incluir<CierreCaja>("Caja");
        await Incluir<CategoriaPersonal>("Finanzas personales");
        await Incluir<IngresoPersonal>("Finanzas personales");
        await Incluir<GastoPersonal>("Finanzas personales");
        await Incluir<GastoHormiga>("Finanzas personales");
        await Incluir<Presupuesto>("Presupuestos");
        await Incluir<Recordatorio>("Agenda y metas");
        await Incluir<MetaAhorro>("Agenda y metas");
        return await Generar("Backup", "xlsx", secciones, ct, true);
    }
}
