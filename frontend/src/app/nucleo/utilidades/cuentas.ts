import { CuentaDto } from '../api/model/cuentaDto';
import { Espacio } from '../api/model/espacio';
import { TipoTransferencia } from '../api/model/tipoTransferencia';
import { ConsultaTabla } from '@app/compartido/modelos/pagina-resultado';
import { valorEnum } from './abastecimiento';
import { centimos, consultaPeriodo } from './comercio';
import { moneda } from './formatos';

export const nombreEspacio = (e: Espacio) => (e === 'Negocio' ? 'Mi negocio' : 'Mi día a día');
export const tiposTransferencia: Record<TipoTransferencia, string> = {
  Interna: 'Transferencia interna',
  RetiroPropietario: 'Retiro del propietario',
  AportePropietario: 'Aporte del propietario',
};
export const puedeArchivar = (c: CuentaDto) => c.estado !== 'Archivado' && c.saldo === 0;
export function proyectar(origen: CuentaDto | undefined, destino: CuentaDto | undefined, monto: number) {
  if (
    !origen ||
    !destino ||
    origen.id === destino.id ||
    origen.estado !== 'Activo' ||
    destino.estado !== 'Activo'
  )
    return null;
  const tipo: TipoTransferencia =
    origen.espacio === destino.espacio
      ? 'Interna'
      : origen.espacio === 'Negocio'
        ? 'RetiroPropietario'
        : 'AportePropietario';
  const importe = centimos(monto);
  const valido =
    Number.isSafeInteger(importe) &&
    importe > 0 &&
    importe / 100 === monto &&
    monto <= origen.saldo &&
    Number.isSafeInteger(centimos(destino.saldo) + importe);
  return {
    tipo,
    nombre: tiposTransferencia[tipo],
    valido,
    detalle: [
      {
        etiqueta: 'Saldo de origen',
        valor:
          moneda(origen.saldo) +
          (valido ? ' → ' + moneda((centimos(origen.saldo) - importe) / 100) : ''),
      },
      {
        etiqueta: 'Saldo de destino',
        valor:
          moneda(destino.saldo) +
          (valido ? ' → ' + moneda((centimos(destino.saldo) + importe) / 100) : ''),
      },
    ],
  };
}
export function consultaTransferencias(q: ConsultaTabla, completa = false) {
  const f = q.filtros;
  return {
    ...consultaPeriodo(q, completa),
    cuentaOrigenId: f['cuentaOrigenId'] || undefined,
    cuentaDestinoId: f['cuentaDestinoId'] || undefined,
    espacio: valorEnum(Espacio, f['espacio']),
    tipo: valorEnum(TipoTransferencia, f['tipo']),
    anulada: f['estado'] ? f['estado'] === 'Anulada' : undefined,
  };
}
