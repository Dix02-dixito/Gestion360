import { EstadoPedido } from '@app/nucleo/api/model/estadoPedido';
import { CanalPedido } from '@app/nucleo/api/model/canalPedido';
import { EstadoVenta } from '@app/nucleo/api/model/estadoVenta';
import { EstadoCobranza } from '@app/nucleo/api/model/estadoCobranza';
import { EstadoDevolucion } from '@app/nucleo/api/model/estadoDevolucion';
import { TipoDocumento } from '@app/nucleo/api/model/tipoDocumento';
import { MetodoPago } from '@app/nucleo/api/model/metodoPago';
import { PedidoDto } from '@app/nucleo/api/model/pedidoDto';
import { VentaDto } from '@app/nucleo/api/model/ventaDto';
import { DeudaDto } from '@app/nucleo/api/model/deudaDto';
import { ConsultaTabla } from '@app/compartido/modelos/pagina-resultado';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';
import { Campo } from '@app/compartido/modelos/campo';
import { consultaBase } from './inventario';
import { ValidatorFn } from '@angular/forms';

export const centimos = (monto: number) => Math.round(monto * 100);
export const importeValido: ValidatorFn = (c) =>
  c.value == null ||
  (typeof c.value === 'number' &&
    Number.isSafeInteger(centimos(c.value)) &&
    centimos(c.value) / 100 === c.value)
    ? null
    : { decimales: true };
export function calcularVenta(subtotal: number, descuento: number, incluido: boolean) {
  const bruto = centimos(subtotal),
    rebaja = centimos(descuento);
  const valido = descuento >= 0 && rebaja <= bruto && descuento === rebaja / 100;
  const neto = valido ? bruto - rebaja : 0;
  const total = incluido ? neto : Math.round((neto * 118) / 100);
  const base = incluido ? Math.round((total * 100) / 118) : neto;
  return {
    subtotal: bruto / 100,
    descuento,
    baseImponible: base / 100,
    igv: (total - base) / 100,
    total: total / 100,
    preciosConIgv: incluido,
    valido,
  };
}
export type Importes = Omit<ReturnType<typeof calcularVenta>, 'valido'>;
export function liquidacion(
  total: number,
  recibido: number,
  metodo: MetodoPago,
  credito: boolean,
  cliente: boolean,
) {
  const diferencia = centimos(recibido) - centimos(total);
  const error =
    recibido < 0 || centimos(recibido) / 100 !== recibido
      ? 'Ingresa un importe válido.'
      : diferencia > 0 && metodo !== 'Efectivo'
        ? 'Solo se puede dar vuelto en efectivo.'
        : diferencia < 0 && !credito
          ? 'Tu negocio no admite ventas al crédito.'
          : diferencia < 0 && !cliente
            ? 'Selecciona un cliente para vender al crédito.'
            : '';
  return { error, saldo: Math.max(0, -diferencia) / 100, vuelto: Math.max(0, diferencia) / 100 };
}
export const nombreEstado: Record<EstadoPedido, string> = {
  Pendiente: 'Pendiente',
  EnPreparacion: 'En preparación',
  Listo: 'Listo',
  Entregado: 'Entregado',
  Cancelado: 'Cancelado',
};
export const siguiente: Partial<Record<EstadoPedido, EstadoPedido>> = {
  Pendiente: 'EnPreparacion',
  EnPreparacion: 'Listo',
  Listo: 'Entregado',
};
export const etiquetaCanal = (canal: CanalPedido) => (canal === 'Telefono' ? 'Teléfono' : canal);
export const opciones = <T extends string>(lista: Record<string, T>, texto: (v: T) => string = String) =>
  Object.values(lista).map((valor) => ({ valor, etiqueta: texto(valor) }));
export const metodos = opciones(MetodoPago);
export const canales = opciones(CanalPedido, etiquetaCanal);
export const fechas: FiltroTabla[] = [
  { clave: 'desde', titulo: 'Desde', tipo: 'fecha' },
  { clave: 'hasta', titulo: 'Hasta', tipo: 'fecha' },
];
export const filtroArchivo: FiltroTabla = {
  clave: 'archivados',
  titulo: 'Vigentes',
  opciones: [{ valor: 'si', etiqueta: 'Archivados' }],
};
export const filtroCanal: FiltroTabla = {
  clave: 'canal',
  titulo: 'Todos los canales',
  opciones: canales,
};
export const filtroPedido: FiltroTabla = {
  clave: 'estado',
  titulo: 'Todos los estados',
  opciones: opciones(EstadoPedido, (e) => nombreEstado[e]),
};
export const campoMetodo: Campo = {
  clave: 'metodo',
  etiqueta: 'Método de pago',
  tipo: 'selector',
  obligatorio: true,
  opciones: metodos,
  inicial: 'Efectivo',
};
export function consultaPeriodo(q: ConsultaTabla, completa = false) {
  const desde = q.filtros['desde'] || undefined,
    hasta = q.filtros['hasta'] || undefined;
  return { ...consultaBase(q, completa), desde, hasta, periodo: desde || hasta ? undefined : q.periodo };
}
const elegir = <T extends string>(valores: Record<string, T>, s: string) =>
  Object.values(valores).find((v) => v === s);
export function consultaVentas(q: ConsultaTabla, completa = false) {
  return {
    ...consultaPeriodo(q, completa),
    clienteId: q.filtros['clienteId'],
    metodo: elegir(MetodoPago, q.filtros['metodo']),
    estado: elegir(EstadoVenta, q.filtros['estado']),
  };
}
export function consultaPedidos(q: ConsultaTabla, completa = false) {
  return {
    ...consultaPeriodo(q, completa),
    clienteId: q.filtros['clienteId'],
    canal: elegir(CanalPedido, q.filtros['canal']),
    estado: elegir(EstadoPedido, q.filtros['estado']),
    archivados: q.filtros['archivados'] === 'si',
  };
}
export function consultaCobros(q: ConsultaTabla, completa = false) {
  return {
    ...consultaPeriodo(q, completa),
    clienteId: q.filtros['clienteId'],
    documento: elegir(TipoDocumento, q.filtros['documento']),
    estado: elegir(EstadoCobranza, q.filtros['estado']),
  };
}
export function consultaDevoluciones(q: ConsultaTabla, completa = false) {
  return {
    ...consultaPeriodo(q, completa),
    estado: elegir(EstadoDevolucion, q.filtros['estado']),
    archivados: q.filtros['archivados'] === 'si',
  };
}
export function deuda(doc: PedidoDto | VentaDto): DeudaDto {
  const pedido = 'fechaEntrega' in doc;
  const vencimiento = pedido ? doc.fechaEntrega : doc.vencimiento;
  return {
    documento: pedido ? 'Pedido' : 'Venta',
    documentoId: doc.id,
    clienteId: doc.clienteId ?? '',
    cliente: doc.cliente,
    fecha: doc.fecha,
    numero: doc.numero,
    vencimiento,
    total: doc.total,
    saldo: doc.saldoPendiente,
    estado: vencimiento && Date.parse(vencimiento) < Date.now() ? 'Vencida' : 'PorCobrar',
    rowVersion: doc.rowVersion,
  };
}
export const finDiaLima = (dia: string) => dia + 'T23:59:59-05:00';
export const fechaHora = (fecha: string) =>
  new Date(fecha).toLocaleString('es-PE', {
    timeZone: 'America/Lima',
    dateStyle: 'medium',
    timeStyle: 'short',
  });

export function disponibleParaDevolver(
  vendida: number,
  previas: readonly {
    id: string;
    productoId?: string | null;
    estado: EstadoDevolucion;
    cantidad: number;
  }[],
  productoId: string,
  excepto?: string,
) {
  const reservadas = previas
    .filter((d) => d.id !== excepto && d.productoId === productoId && d.estado !== 'Rechazada')
    .reduce((s, d) => s + d.cantidad, 0);
  return Math.max(0, vendida - reservadas);
}
