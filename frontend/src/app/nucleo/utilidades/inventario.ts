import { EstadoRegistro } from '../api/model/estadoRegistro';
import { SituacionStock } from '../api/model/situacionStock';
import { TipoMovimientoInventario } from '../api/model/tipoMovimientoInventario';
import { MotivoAjuste } from '../api/model/motivoAjuste';
import { ConsultaTabla } from '@app/compartido/modelos/pagina-resultado';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';
import { OpcionSelect } from '@app/compartido/modelos/opcion-select';

export const tiposMovimiento: Record<TipoMovimientoInventario, string> = {
  EntradaCompra: 'Entrada por compra',
  SalidaVenta: 'Salida por venta',
  EntradaProduccion: 'Entrada por producción',
  ConsumoProduccion: 'Consumo de insumos',
  AjustePositivo: 'Ajuste positivo',
  AjusteNegativo: 'Ajuste negativo',
  DevolucionCliente: 'Devolución de cliente',
  AnulacionVenta: 'Anulación de venta',
  AnulacionCompra: 'Anulación de compra',
  SalidaCambio: 'Salida por cambio',
};
export const motivos: Record<MotivoAjuste, string> = {
  ConteoFisico: 'Conteo físico',
  MermaODano: 'Merma o daño',
  Vencido: 'Vencido',
  Muestra: 'Muestra',
  RoboPerdida: 'Robo o pérdida',
  ErrorRegistro: 'Error de registro',
};
export const filtroEstado: FiltroTabla = {
  clave: 'estado',
  titulo: 'Todos los estados',
  opciones: Object.values(EstadoRegistro).map((valor) => ({ valor, etiqueta: valor })),
};
export const estadosEditables: OpcionSelect[] = [
  { valor: 'Activo', etiqueta: 'Activo' },
  { valor: 'Inactivo', etiqueta: 'Inactivo' },
];
export const filtroStock: FiltroTabla = {
  clave: 'situacion',
  titulo: 'Todas las existencias',
  opciones: Object.values(SituacionStock).map((valor) => ({
    valor,
    etiqueta: valor === 'StockBajo' ? 'Stock bajo' : valor,
  })),
};
export function consultaBase(q: ConsultaTabla, completa = false) {
  return {
    ...(!completa ? { page: q.page, pageSize: q.pageSize } : {}),
    sortBy: q.sortBy,
    sortDir: q.sortDir,
    search: q.search,
  };
}
export function consultaPorEstado(q: ConsultaTabla, completa = false) {
  return {
    ...consultaBase(q, completa),
    estado: Object.values(EstadoRegistro).find((e) => e === q.filtros['estado']),
  };
}
export function consultaProductos(q: ConsultaTabla, completa = false) {
  const f = q.filtros;
  return {
    ...consultaPorEstado(q, completa),
    situacion: Object.values(SituacionStock).find((e) => e === f['situacion']),
    categoriaId: f['categoriaId'],
    proveedorId: f['proveedorId'],
  };
}
export function consultaMovimientos(q: ConsultaTabla, productoId?: string, completa = false) {
  const f = q.filtros;
  const desde = f['desde'],
    hasta = f['hasta'];
  return {
    ...consultaBase(q, completa),
    productoId: productoId || f['productoId'],
    tipo: Object.values(TipoMovimientoInventario).find((t) => t === f['tipo']),
    desde,
    hasta,
    periodo: desde || hasta ? undefined : q.periodo,
  };
}
export function rentabilidad(costo: number, precio: number) {
  const centimos = Math.round(precio * 100) - Math.round(costo * 100);
  return { margen: precio > 0 ? centimos / precio : 0, ganancia: centimos / 100, viable: centimos > 0 };
}
export function proyectarStock(stock: number, cantidad: number, aumentar: boolean) {
  if (!Number.isInteger(cantidad) || cantidad < 1) return null;
  const nuevo = stock + (aumentar ? cantidad : -cantidad);
  return nuevo >= 0 && nuevo <= 2147483647 ? nuevo : null;
}
export function etiquetaPeriodo(fecha: string) {
  const mes = fecha.length === 7;
  const texto = new Date(fecha + (mes ? '-01' : '') + 'T12:00:00Z').toLocaleDateString('es-PE', {
    timeZone: 'America/Lima',
    month: 'short',
    day: mes ? undefined : 'numeric',
  });
  return texto[0].toUpperCase() + texto.slice(1).replace('.', '');
}
