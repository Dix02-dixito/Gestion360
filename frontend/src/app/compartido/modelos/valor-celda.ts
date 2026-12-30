import { ColumnaTabla } from './columna-tabla';
import { moneda, porcentaje, fechaCorta } from '@app/nucleo/utilidades/formatos';
export function valorCelda<T>(fila: T, col: ColumnaTabla<T>) {
  if (col.texto) return col.texto(fila);
  const valor = fila[col.clave];
  if (valor == null || valor === '') return '—';
  if (typeof valor === 'number') {
    if (col.tipo === 'moneda') return moneda(valor);
    if (col.tipo === 'porcentaje') return porcentaje(valor);
  }
  if (typeof valor === 'string' && col.tipo === 'fecha') return fechaCorta(valor);
  return String(valor);
}
