import { Campo } from '@app/compartido/modelos/campo';
import { ConsultaTabla } from '@app/compartido/modelos/pagina-resultado';
import { CuentaDto } from '../api/model/cuentaDto';
import { ClaseAbc } from '../api/model/claseAbc';
import { EstadoMovimiento } from '../api/model/estadoMovimiento';
import { MovimientoDto } from '../api/model/movimientoDto';
import { OrigenMovimiento } from '../api/model/origenMovimiento';
import { TipoMovimiento } from '../api/model/tipoMovimiento';
import { valorEnum } from './abastecimiento';
import { consultaPeriodo, centimos, opciones } from './comercio';
import { moneda } from './formatos';
import { consultaPorEstado } from './inventario';

export const tipos = opciones(TipoMovimiento);
export const filtroTipo = { clave: 'tipo', titulo: 'Todos los tipos', opciones: tipos };
export const origenes: Record<OrigenMovimiento, string> = {
  Manual: 'Manual',
  Cobro: 'Cobro',
  Compra: 'Compra',
  PagoProveedor: 'Pago a proveedor',
  Devolucion: 'Devolución',
  Transferencia: 'Transferencia',
  IngresoPersonal: 'Ingreso personal',
  GastoPersonal: 'Gasto personal',
  Recurrente: 'Recurrente',
  Anulacion: 'Anulación',
};
export function campoCuenta(cuentas: readonly CuentaDto[]): Campo {
  return {
    clave: 'cuentaId',
    etiqueta: 'Cuenta del negocio',
    tipo: 'selector',
    obligatorio: true,
    opciones: cuentas.map((c) => ({ valor: c.id, etiqueta: c.nombre + ' · ' + moneda(c.saldo) })),
  };
}
export const consultaCategorias = (q: ConsultaTabla, completa = false) => ({
  ...consultaPorEstado(q, completa),
  tipo: valorEnum(TipoMovimiento, q.filtros['tipo']),
});
export const consultaCierres = (q: ConsultaTabla, completa = false) => ({
  ...consultaPeriodo(q, completa),
  cuentaId: q.filtros['cuentaId'] || undefined,
});
export function consultaCaja(q: ConsultaTabla, completa = false) {
  const f = q.filtros;
  return {
    ...consultaCierres(q, completa),
    tipo: valorEnum(TipoMovimiento, f['tipo']),
    categoriaId: f['categoriaId'] || undefined,
    origen: valorEnum(OrigenMovimiento, f['origen']),
    estado: valorEnum(EstadoMovimiento, f['estado']),
    recurrente: f['recurrente'] ? f['recurrente'] === 'si' : undefined,
  };
}
export function consultaProductosAbc(q: ConsultaTabla, completa = false) {
  return {
    ...consultaPeriodo(q, completa),
    categoriaId: q.filtros['categoriaId'] || undefined,
    clasificacion: valorEnum(ClaseAbc, q.filtros['clasificacion']),
  };
}
export function advertenciaAnulacion(m: Pick<MovimientoDto, 'estado' | 'origen' | 'recurrente'>) {
  if (m.estado !== 'Vigente') return '';
  switch (m.origen) {
    case 'Transferencia':
      return 'Se revertirá el movimiento en las dos cuentas de la transferencia.';
    case 'PagoProveedor':
      return 'El monto volverá a la cuenta y se reabrirá la deuda con el proveedor.';
    case 'Manual':
    case 'Recurrente':
      return (
        'Se revertirá el importe en la cuenta.' +
        (m.recurrente ? ' También se detendrán las próximas ejecuciones.' : '')
      );
    default:
      return '';
  }
}
export function saldoPrevisto(saldo: number, monto: number, tipo: TipoMovimiento) {
  return (centimos(saldo) + (tipo === 'Ingreso' ? 1 : -1) * centimos(monto)) / 100;
}
export function arqueo(esperado: number, contado: number) {
  const diferencia = (centimos(contado) - centimos(esperado)) / 100;
  return {
    diferencia,
    concepto: diferencia < 0 ? 'Faltante' : diferencia > 0 ? 'Sobrante' : 'Caja cuadrada',
    tono: diferencia === 0 ? ('ok' as const) : ('aviso' as const),
  };
}
