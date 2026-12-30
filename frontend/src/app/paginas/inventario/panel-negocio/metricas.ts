import {
  LucideShoppingCart,
  LucideWallet,
  LucideReceipt,
  LucideTrendingUp,
  LucidePercent,
  LucidePackage,
  LucideClipboardList,
  LucideTriangleAlert,
  LucideIcon,
} from '@lucide/angular';
import { DashboardDto } from '@app/nucleo/api/model/dashboardDto';
import { Indicador } from '@app/nucleo/api/model/indicador';
import { IndicadoresDto } from '@app/nucleo/api/model/indicadoresDto';
import { SerieDto } from '@app/nucleo/api/model/serieDto';
import { GrupoMontoDto } from '@app/nucleo/api/model/grupoMontoDto';
import { RendimientoDto } from '@app/nucleo/api/model/rendimientoDto';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { moneda, porcentaje } from '@app/nucleo/utilidades/formatos';
import { etiquetaPeriodo } from '@app/nucleo/utilidades/inventario';
import { ConfiguracionGrafico } from '@app/nucleo/utilidades/graficos';

export function indicadores(k: IndicadoresDto) {
  const crear = (
    nombre: string,
    indicador: Indicador,
    icono: LucideIcon,
    formato: (valor: number) => string = moneda,
    tono: IndicadorVista['tono'] = 'acento',
    inverso = false,
  ): IndicadorVista => ({
    nombre,
    valor: formato(indicador.valor),
    icono,
    tono,
    inverso,
    variacion: indicador.variacionPorcentaje,
    detalle:
      indicador.variacionPorcentaje == null ? 'Anterior · ' + formato(indicador.anterior) : undefined,
  });
  return [
    crear('Ventas totales', k.ventasTotales, LucideShoppingCart),
    crear('Dinero cobrado', k.dineroCobrado, LucideWallet, moneda, 'ok'),
    crear('Gastos', k.gastos, LucideReceipt, moneda, 'peligro', true),
    crear('Ganancias', k.ganancias, LucideTrendingUp, moneda, 'ok'),
    crear('Margen de rentabilidad', k.margenRentabilidad, LucidePercent, porcentaje),
    crear('Inversión en inventario', k.inversionInventario, LucidePackage),
    crear('Pedidos pendientes', k.pedidosPendientes, LucideClipboardList, String, 'aviso', true),
    crear(
      'Productos con stock bajo',
      k.productosStockBajo,
      LucideTriangleAlert,
      String,
      'peligro',
      true,
    ),
  ];
}
export function tendencia(
  datos: SerieDto[],
  nombre: string,
  tipo: 'linea' | 'barras' = 'linea',
): ConfiguracionGrafico {
  return {
    tipo,
    etiquetas: datos.map((d) => etiquetaPeriodo(d.periodo)),
    series: [{ nombre, valores: datos.map((d) => d.monto), relleno: true }],
  };
}
function distribucion(datos: GrupoMontoDto[], nombre: string): ConfiguracionGrafico {
  return {
    tipo: 'dona',
    etiquetas: datos.map((d) => d.nombre),
    series: [{ nombre, valores: datos.map((d) => d.monto) }],
  };
}
function ranking(datos: RendimientoDto[], unidades = false): ConfiguracionGrafico {
  const top = datos.slice(0, 5);
  return {
    tipo: 'horizontales',
    unidad: unidades ? 'numero' : 'soles',
    etiquetas: top.map((p) => p.nombre),
    series: [
      {
        nombre: unidades ? 'Unidades' : 'Ganancia',
        valores: top.map((p) => (unidades ? p.unidades : p.ganancia)),
        color: unidades ? '#006D5F' : '#554294',
      },
    ],
  };
}
export function graficos(d: DashboardDto, h: DashboardDto) {
  const flujo: ConfiguracionGrafico = {
    tipo: 'barras',
    etiquetas: h.ingresosVsEgresos.map((f) => etiquetaPeriodo(f.mes)),
    series: [
      { nombre: 'Ingresos', valores: h.ingresosVsEgresos.map((f) => f.ingresos) },
      { nombre: 'Egresos', valores: h.ingresosVsEgresos.map((f) => f.egresos), color: '#C2412D' },
    ],
  };
  return {
    categorias: {
      titulo: 'Categorías con más ingresos',
      subtitulo: 'Distribución de ventas',
      datos: distribucion(d.categoriasConMasIngresos, 'Ventas'),
    },
    analisis: [
      { titulo: 'Ingresos vs. egresos', subtitulo: 'Flujo de caja de seis meses', datos: flujo },
      {
        titulo: 'Ganancias mensuales',
        subtitulo: 'Resultado neto de seis meses',
        datos: tendencia(h.gananciasMensuales, 'Ganancia', 'barras'),
      },
      {
        titulo: 'Productos más vendidos',
        subtitulo: 'Unidades vendidas',
        datos: ranking(d.masVendidos, true),
      },
      {
        titulo: 'Productos más rentables',
        subtitulo: 'Ganancia por producto',
        datos: ranking(d.masRentables),
      },
      {
        titulo: 'Gastos por categoría',
        subtitulo: 'Distribución de egresos',
        datos: distribucion(d.gastosPorCategoria, 'Gastos'),
      },
    ],
  };
}
export function listas(d: DashboardDto) {
  return [
    {
      titulo: 'Mayor rotación',
      subtitulo: 'Tiempo estimado para agotar el stock',
      filas: d.mayorRotacion.map((p) => ({
        id: p.productoId,
        nombre: p.nombre,
        detalle: p.unidades === 1 ? '1 unidad vendida' : p.unidades + ' unidades vendidas',
        valor:
          p.diasParaAgotar == null
            ? 'Sin estimación'
            : p.diasParaAgotar + (p.diasParaAgotar === 1 ? ' día' : ' días'),
      })),
    },
    {
      titulo: 'Productos sin movimiento',
      subtitulo: 'Menos de 10 ventas en 30 días · Valor inmovilizado',
      filas: d.sinMovimiento.map((p) => ({
        id: p.productoId,
        nombre: p.nombre,
        detalle:
          p.ventas30Dias + (p.ventas30Dias === 1 ? ' venta · ' : ' ventas · ') + p.stock + ' en stock',
        valor: moneda(p.montoInmovilizado),
      })),
    },
    {
      titulo: 'Pedidos más frecuentes',
      subtitulo: 'Productos que más solicitan tus clientes',
      filas: d.pedidosMasFrecuentes.map((p) => ({
        id: p.productoId,
        nombre: p.nombre,
        detalle: p.unidades === 1 ? '1 unidad' : p.unidades + ' unidades',
        valor: p.pedidos + (p.pedidos === 1 ? ' pedido' : ' pedidos'),
      })),
    },
  ];
}
