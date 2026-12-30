import {
  limites,
  moverMes,
  fechaDatos,
  fechaLocal,
  consultaPersonal,
  preparacion,
  comparacion,
} from '@app/nucleo/utilidades/personal';
import { rutasPersonales } from './dia-a-dia.routes';
describe('Finanzas personales', () => {
  it('cambia de año y considera los días de febrero bisiesto', () => {
    expect(moverMes({ anio: 2026, mes: 12 }, 1)).toEqual({ anio: 2027, mes: 1 });
    expect(limites({ anio: 2024, mes: 2 })).toEqual({ desde: '2024-02-01', hasta: '2024-02-29' });
  });
  it('preserva la hora original al editar un registro del día anterior en Lima', () => {
    const fecha = '2026-05-01T02:00:00Z';
    expect(fechaLocal(fecha)).toBe('2026-04-30');
    expect(fechaDatos('2026-04-30', fecha)).toBe(fecha);
    expect(fechaDatos('2026-05-01', fecha)).toBe('2026-05-01T00:00:00-05:00');
  });
  it('exporta con las fechas y filtros del listado sin limitar la página', () => {
    const filtros = {
      desde: '2026-04-01',
      tipo: 'Fijo',
      categoriaId: 'hogar',
      estado: 'Activo',
      frecuencia: 'Mensual',
      cuentaId: 'caja',
    };
    const q = consultaPersonal(
      { page: 2, pageSize: 8, periodo: 'anio', filtros, search: 'luz', sortDir: 'asc' },
      true,
    );
    expect(q).toMatchObject(filtros);
    expect(q.page).toBeUndefined();
    expect(q.periodo).toBeUndefined();
  });
  it('exige categoría en gastos y permite ingresos sin categoría', () => {
    for (const tipo of ['Gasto', 'Ingreso'] as const)
      expect(preparacion(tipo, [], []).campos.find((c) => c.clave === 'categoriaId')?.obligatorio).toBe(
        tipo === 'Gasto',
      );
  });
  it('mantiene el ahorro negativo en el gráfico', () => {
    const g = comparacion([
      { mes: '2026-03', ingresos: 10, gastos: 17, ahorro: -7, ahorroAcumulado: -7 },
    ]);
    expect(g.tipo === 'combinado' && g.series[2].valores).toEqual([-7]);
  });
  it('registra nueve rutas independientes con carga diferida', () => {
    expect(new Set(rutasPersonales.map((r) => r.path)).size).toBe(9);
    expect(rutasPersonales.every((r) => r.path?.startsWith('personal/') && r.loadComponent)).toBe(true);
  });
});
