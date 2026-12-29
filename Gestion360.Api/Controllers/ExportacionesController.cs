using Gestion360.Application.Abastecimiento;
using Gestion360.Application.Archivos;
using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Application.Exportaciones;
using Gestion360.Application.Finanzas;
using Gestion360.Application.Personal;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Gestion360.Api.Controllers;

/// <summary>Descarga de listados completos con los filtros de la consulta original.</summary>
[Route("api/v1")]
public sealed class ExportacionesController(ISender bus) : PrivadoController(bus)
{
    private const string Excel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private async Task<IActionResult> Descargar(IRequest<Descarga> consulta, CancellationToken ct)
    {
        var archivo = await Bus.Send(consulta, ct);
        return File(archivo.Datos, archivo.Tipo, archivo.Nombre);
    }

    /// <summary>Descarga las 15 hojas con los datos e historial del administrador.</summary>
    [HttpGet("perfil/backup"), ProducesResponseType<FileContentResult>(200, Excel)]
    public Task<IActionResult> Backup(CancellationToken ct) => Descargar(new CopiaSeguridad(), ct);

    /// <summary>Exporta en conjunto resultados, márgenes, ventas, rendimiento y recomendaciones.</summary>
    [HttpGet("reportes/financiero/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Financiero([FromQuery] EstadoResultados filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new InformeFinanciero(filtros, formato), ct);

    /// <summary>Exporta movimientos de caja en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("caja/movimientos/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> CajaMovimientos([FromQuery] FiltrosCaja filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Movimientos de caja", formato, new Fuente("Movimientos de caja", p => new ListarCaja(filtros with { Page = p, PageSize = 100 }))), ct);

    /// <summary>Exporta resumen de caja en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("caja/resumen/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> CajaResumen([FromQuery] ResumenCaja filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Resumen de caja", formato, new Fuente("Resumen de caja", p => filtros)), ct);

    /// <summary>Exporta cierres de caja en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("caja/cierres/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> CajaCierres([FromQuery] ListarCierres filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Cierres de caja", formato, new Fuente("Cierres de caja", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta categorías en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("categorias/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Categorias([FromQuery] FiltrosCatalogo filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Categorías", formato, new Fuente("Categorías", p => new ListarCategorias(filtros with { Page = p, PageSize = 100 }))), ct);

    /// <summary>Exporta categorías financieras en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("finanzas/categorias/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> CategoriasFinancieras([FromQuery] ListarCategoriasFinancieras filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Categorías financieras", formato, new Fuente("Categorías financieras", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta categorías personales en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("personal/categorias/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> CategoriasPersonales([FromQuery] ListarCategoriasPersonales filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Categorías personales", formato, new Fuente("Categorías personales", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta clientes en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("clientes/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Clientes([FromQuery] FiltrosCatalogo filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Clientes", formato, new Fuente("Clientes", p => new ListarClientes(filtros with { Page = p, PageSize = 100 }))), ct);

    /// <summary>Exporta cuentas por cobrar en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("cuentas-por-cobrar/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Cobros([FromQuery] CuentasPorCobrar filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Cuentas por cobrar", formato, new Fuente("Cuentas por cobrar", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta compras en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("compras/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Compras([FromQuery] ListarCompras filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Compras", formato, new Fuente("Compras", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta cuentas en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("cuentas/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Cuentas([FromQuery] ListarCuentas filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Cuentas", formato, new Fuente("Cuentas", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta patrimonio en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("cuentas/resumen/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> CuentasResumen(CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Patrimonio", formato, new Fuente("Patrimonio", p => new ResumenCuentas())), ct);

    /// <summary>Exporta movimientos de cuenta en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("cuentas/{id:guid}/movimientos/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> CuentasMovimientos(Guid id, [FromQuery] FiltrosCaja filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Movimientos de cuenta", formato, new Fuente("Movimientos de cuenta", p => new ListarCaja(filtros with { Page = p, PageSize = 100 }, id))), ct);

    /// <summary>Exporta cuentas por pagar en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("cuentas-por-pagar/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> CuentasPorPagar([FromQuery] ListarPorPagar filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Cuentas por pagar", formato, new Fuente("Cuentas por pagar", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta devoluciones en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("devoluciones/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Devoluciones([FromQuery] ListarDevoluciones filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Devoluciones", formato, new Fuente("Devoluciones", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta resumen de espacios en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("espacios/resumen/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> EspaciosResumen(CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Resumen de espacios", formato, new Fuente("Resumen de espacios", p => new ResumenEspacios())), ct);

    /// <summary>Exporta gastos hormiga en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("personal/gastos-hormiga/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> GastosHormiga([FromQuery] ListarHormiga filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Gastos hormiga", formato, new Fuente("Gastos hormiga", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta análisis de gastos hormiga en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("personal/gastos-hormiga/analisis/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> GastosHormigaAnalisis([FromQuery] AnalisisHormiga filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Análisis de gastos hormiga", formato, new Fuente("Análisis de gastos hormiga", p => filtros)), ct);

    /// <summary>Exporta gastos personales en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("personal/gastos/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> GastosPersonales([FromQuery] FiltrosPersonales filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Gastos personales", formato, new Fuente("Gastos personales", p => new ListarGastos(filtros with { Page = p, PageSize = 100 }))), ct);

    /// <summary>Exporta imágenes de producto en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("productos/{id:guid}/imagenes/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Imagenes(Guid id, [FromQuery] FiltrosGaleria filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Imágenes de producto", formato, new Fuente("Imágenes de producto", p => new ListarImagenes(id, filtros with { Page = p, PageSize = 100 }))), ct);

    /// <summary>Exporta ingresos personales en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("personal/ingresos/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> IngresosPersonales([FromQuery] FiltrosPersonales filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Ingresos personales", formato, new Fuente("Ingresos personales", p => new ListarIngresos(filtros with { Page = p, PageSize = 100 }))), ct);

    /// <summary>Exporta existencias en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("inventario/existencias/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> InventarioExistencias([FromQuery] FiltrosProductos filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Existencias", formato, new Fuente("Existencias", p => new Existencias(filtros with { Page = p, PageSize = 100 }))), ct);

    /// <summary>Exporta movimientos de inventario en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("inventario/movimientos/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> InventarioMovimientos([FromQuery] FiltrosMovimientos filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Movimientos de inventario", formato, new Fuente("Movimientos de inventario", p => new ListarMovimientos(filtros with { Page = p, PageSize = 100 }))), ct);

    /// <summary>Exporta lotes en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("lotes/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Lotes([FromQuery] ListarLotes filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Lotes", formato, new Fuente("Lotes", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta materias primas en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("materias-primas/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> MateriasPrimas([FromQuery] FiltrosMaterias filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Materias primas", formato, new Fuente("Materias primas", p => new ListarMaterias(filtros with { Page = p, PageSize = 100 }))), ct);

    /// <summary>Exporta metas en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("personal/metas/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Metas([FromQuery] ListarMetas filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Metas", formato, new Fuente("Metas", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta dashboard negocio en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("negocio/dashboard/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> NegocioDashboard([FromQuery] DashboardNegocio filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Dashboard negocio", formato, new Fuente("Dashboard negocio", p => filtros)), ct);

    /// <summary>Exporta notificaciones en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("notificaciones/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Notificaciones([FromQuery] ListarNotificaciones filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Notificaciones", formato, new Fuente("Notificaciones", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta pedidos en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("pedidos/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Pedidos([FromQuery] FiltrosPedidos filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Pedidos", formato, new Fuente("Pedidos", p => new ListarPedidos(filtros with { Page = p, PageSize = 100 }))), ct);

    /// <summary>Exporta kanban de pedidos en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("pedidos/kanban/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> PedidosKanban([FromQuery] FiltrosPedidos filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Kanban de pedidos", formato, new Fuente("Kanban de pedidos", p => new Kanban(filtros with { Page = p, PageSize = 100 }))), ct);

    /// <summary>Exporta dashboard personal en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("personal/dashboard/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> PersonalDashboard([FromQuery] DashboardPersonal filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Dashboard personal", formato, new Fuente("Dashboard personal", p => filtros)), ct);

    /// <summary>Exporta calendario personal en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("personal/calendario/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> PersonalCalendario([FromQuery] CalendarioPersonal filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Calendario personal", formato, new Fuente("Calendario personal", p => filtros)), ct);

    /// <summary>Exporta reporte personal en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("personal/reportes/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> PersonalReportes([FromQuery] ReportesPersonales filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Reporte personal", formato, new Fuente("Reporte personal", p => filtros)), ct);

    /// <summary>Exporta productos pos en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("pos/productos/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> PosProductos([FromQuery] FiltrosProductos filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Productos POS", formato, new Fuente("Productos POS", p => new ListarProductos(filtros with { Page = p, PageSize = 100 }, true))), ct);

    /// <summary>Exporta presupuestos en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("personal/presupuestos/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Presupuestos([FromQuery] ListarPresupuestos filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Presupuestos", formato, new Fuente("Presupuestos", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta productos en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("productos/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Productos([FromQuery] FiltrosProductos filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Productos", formato, new Fuente("Productos", p => new ListarProductos(filtros with { Page = p, PageSize = 100 }))), ct);

    /// <summary>Exporta proveedores en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("proveedores/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Proveedores([FromQuery] FiltrosAbastecimiento filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Proveedores", formato, new Fuente("Proveedores", p => new ListarProveedores(filtros with { Page = p, PageSize = 100 }))), ct);

    /// <summary>Exporta recetas en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("recetas/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Recetas([FromQuery] FiltrosRecetas filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Recetas", formato, new Fuente("Recetas", p => new ListarRecetas(filtros with { Page = p, PageSize = 100 }))), ct);

    /// <summary>Exporta costeo en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("recetas/{id:guid}/costeo/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> RecetasCosteo(Guid id, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Costeo", formato, new Fuente("Costeo", p => new CostearReceta(id))), ct);

    /// <summary>Exporta simulación de precio en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("recetas/{id:guid}/simular-precio/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> RecetasSimularPrecio(Guid id, [FromQuery] decimal precio, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Simulación de precio", formato, new Fuente("Simulación de precio", p => new SimularPrecio(id, precio))), ct);

    /// <summary>Exporta disponibilidad en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("recetas/{id:guid}/disponibilidad/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> RecetasDisponibilidad(Guid id, CancellationToken ct, [FromQuery] int lotes = 1, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Disponibilidad", formato, new Fuente("Disponibilidad", p => new Disponibilidad(id, lotes))), ct);

    /// <summary>Exporta recordatorios en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("personal/recordatorios/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Recordatorios([FromQuery] ListarRecordatorios filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Recordatorios", formato, new Fuente("Recordatorios", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta estado de resultados en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("reportes/estado-resultados/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> ReportesEstadoResultados([FromQuery] EstadoResultados filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Estado de resultados", formato, new Fuente("Estado de resultados", p => filtros)), ct);

    /// <summary>Exporta comparativo mensual en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("reportes/comparativo-mensual/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> ReportesComparativoMensual([FromQuery] ComparativoMensual filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Comparativo mensual", formato, new Fuente("Comparativo mensual", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta ventas por método en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("reportes/ventas-por-metodo/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> ReportesVentasPorMetodo([FromQuery] VentasPorMetodo filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Ventas por método", formato, new Fuente("Ventas por método", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta margen mensual en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("reportes/margen-mensual/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> ReportesMargenMensual([FromQuery] MargenMensual filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Margen mensual", formato, new Fuente("Margen mensual", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta rendimiento de productos en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("reportes/rendimiento-productos/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> ReportesRendimientoProductos([FromQuery] RendimientoProductos filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Rendimiento de productos", formato, new Fuente("Rendimiento de productos", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta recomendaciones en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("reportes/recomendaciones/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> ReportesRecomendaciones([FromQuery] Recomendaciones filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Recomendaciones", formato, new Fuente("Recomendaciones", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta transferencias en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("transferencias/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Transferencias([FromQuery] ListarTransferencias filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Transferencias", formato, new Fuente("Transferencias", p => filtros with { Page = p, PageSize = 100 })), ct);

    /// <summary>Exporta ventas en XLSX, CSV o PDF con todos los resultados filtrados.</summary>
    [HttpGet("ventas/exportar"), ProducesResponseType<FileContentResult>(200, Excel, "text/csv", "application/pdf")]
    public Task<IActionResult> Ventas([FromQuery] ListarVentas filtros, CancellationToken ct, [FromQuery] string formato = "xlsx") =>
        Descargar(new Exportar("Ventas", formato, new Fuente("Ventas", p => filtros with { Page = p, PageSize = 100 })), ct);
}
