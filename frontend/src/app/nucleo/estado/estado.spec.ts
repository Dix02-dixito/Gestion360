import { periodos } from './estado-periodo';
import { actual, pantallas } from './navegacion';
import { moneda } from '../utilidades/formatos';

describe('Navegación y localización', () => {
  it('identifica el submenú del detalle y de una URL con filtros', () => {
    expect(actual('/negocio/productos/abc/editar')?.ruta).toBe('/negocio/productos');
    expect(actual('/negocio/pedidos?vista=tablero')?.ruta).toBe('/negocio/pedidos');
    expect(actual('/cuentas/transferencias')?.nombre).toBe('Transferencias');
    expect(new Set(pantallas.map((p) => p.ruta)).size).toBe(pantallas.length);
  });
  it('calcula el período según Lima, incluido el cambio de año', () => {
    const ultimasHoras = periodos(new Date('2027-01-01T03:00:00Z'));
    expect(ultimasHoras[0].nombre).toBe('Diciembre 2026');
    expect(ultimasHoras[4].nombre).toBe('Año 2026');
    const enero = periodos(new Date('2027-01-01T05:00:00Z'));
    expect(enero[0].nombre).toBe('Enero 2027');
    expect(enero[1].nombre).toBe('Diciembre 2026');
  });
  it('formatea soles con separador de miles y dos decimales', () =>
    expect(moneda(1234.5)).toBe('S/ 1,234.50'));
});
