import { rutas } from '@app/app.routes';
import { rutasPrincipales } from '@app/principal.routes';
import { CuentaDto } from '@app/nucleo/api/model/cuentaDto';
import { proyectar, puedeArchivar, consultaTransferencias } from '@app/nucleo/utilidades/cuentas';
import { modulos } from '../indice-vistas/modulos';

const caja: CuentaDto = {
  id: 'caja',
  nombre: 'Caja',
  tipo: 'Efectivo',
  espacio: 'Negocio',
  saldoInicial: 0,
  saldo: 100.1,
  estado: 'Activo',
  rowVersion: 'version',
};
const ahorro: CuentaDto = { ...caja, id: 'ahorro', nombre: 'Ahorros', espacio: 'Personal', saldo: 0.2 };

describe('Cuentas y transferencias', () => {
  it('distingue retiros, aportes y operaciones internas sin modificar los saldos', () => {
    const retiro = proyectar(caja, ahorro, 0.1);
    expect(retiro?.tipo).toBe('RetiroPropietario');
    expect(retiro?.detalle.map((d) => d.valor)).toEqual(['S/ 100.10 → S/ 100.00', 'S/ 0.20 → S/ 0.30']);
    expect(proyectar(ahorro, caja, 0.2)?.tipo).toBe('AportePropietario');
    expect(proyectar(caja, { ...ahorro, espacio: 'Negocio' }, 1)?.tipo).toBe('Interna');
    expect(caja.saldo).toBe(100.1);
    expect(ahorro.saldo).toBe(0.2);
  });
  it('requiere dos cuentas activas diferentes y un importe positivo válido con fondos', () => {
    expect(proyectar(caja, caja, 1)).toBeNull();
    expect(proyectar(undefined, ahorro, 1)).toBeNull();
    expect(proyectar(caja, { ...ahorro, estado: 'Inactivo' }, 1)).toBeNull();
    expect(proyectar({ ...caja, estado: 'Archivado' }, ahorro, 1)).toBeNull();
    for (const monto of [100.11, 0, -1, NaN, 0.001, 1.315]) {
      expect(proyectar(caja, ahorro, monto)?.valido).toBe(false);
    }
    expect(proyectar(caja, ahorro, caja.saldo)?.valido).toBe(true);
  });
  it('solo permite archivar una cuenta sin saldo que aún no se ha archivado', () => {
    expect(puedeArchivar(caja)).toBe(false);
    expect(puedeArchivar({ ...caja, saldo: -1 })).toBe(false);
    expect(puedeArchivar({ ...caja, saldo: 0 })).toBe(true);
    expect(puedeArchivar({ ...caja, saldo: 0, estado: 'Archivado' })).toBe(false);
  });
  it('mantiene los filtros de la transferencia al exportar todas las páginas', () => {
    const q = {
      page: 2,
      pageSize: 8,
      periodo: 'mes-actual',
      search: 'aporte',
      filtros: {
        cuentaOrigenId: ahorro.id,
        cuentaDestinoId: caja.id,
        espacio: 'Personal',
        estado: 'Anulada',
        tipo: 'AportePropietario',
        desde: '2026-10-10',
      },
    };
    const todo = consultaTransferencias(q, true);
    expect(todo).not.toHaveProperty('page');
    expect(todo).not.toHaveProperty('pageSize');
    expect(todo).toMatchObject({
      cuentaOrigenId: ahorro.id,
      cuentaDestinoId: caja.id,
      espacio: 'Personal',
      anulada: true,
      tipo: 'AportePropietario',
      desde: '2026-10-10',
      periodo: undefined,
      search: 'aporte',
    });
    expect(consultaTransferencias(q)).toEqual({ ...todo, page: 2, pageSize: 8 });
  });
});

describe('Índice de vistas', () => {
  it('enlaza las 46 vistas numeradas de los siete módulos a rutas reales de carga diferida', () => {
    const vistas = modulos.flatMap((m) => m.vistas);
    expect(modulos).toHaveLength(7);
    expect(vistas.map((v) => Number(v.numero))).toEqual(Array.from({ length: 46 }, (_, i) => i + 1));
    expect(new Set(vistas.map((v) => v.ruta)).size).toBe(46);
    const destinos = [...rutas.flatMap((r) => r.children ?? []), ...rutasPrincipales]
      .filter((r) => r.loadComponent)
      .map((r) => '/' + r.path);
    for (const v of vistas) expect(destinos).toContain(v.ruta);
    expect(destinos).toContain('/indice');
  });
});
