import { ProveedoresComponent } from './proveedores/proveedores.component';
import { HttpContext, provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { vi } from 'vitest';
import { origenApi } from '@entornos/environment';
import { provideApi } from '@app/nucleo/api/provide-api';
import { interceptorErrores } from '@app/nucleo/autenticacion/interceptor-errores';
import {
  ArticuloCosto,
  LineasCosto,
  consultaCompras,
  consultaPagos,
  consultaLotes,
  consultaMaterias,
  consultaRecetas,
  fechaRegistro,
  resumenCompra,
  validarCantidad,
} from '@app/nucleo/utilidades/abastecimiento';
import { fechaCorta } from '@app/nucleo/utilidades/formatos';
import { ConsultaTabla } from '@app/compartido/modelos/pagina-resultado';
import { ResultadoProduccion } from '@app/compartido/modelos/resultado-produccion';
import { crearFormulario } from '@app/compartido/modelos/campo';
import { FormularioCompraComponent } from './formulario-compra/formulario-compra.component';
import { MateriasPrimasComponent } from '../produccion/materias-primas/materias-primas.component';
import { rutasCompras } from './compras.routes';
import { rutasProduccion } from '../produccion/produccion.routes';

const articulo: ArticuloCosto = {
  id: 'p1',
  tipo: 'Producto',
  nombre: 'ATK 68 HE',
  unidad: 'und',
  costo: 150,
  stock: 1,
};
const film: ArticuloCosto = {
  id: 'm1',
  tipo: 'MateriaPrima',
  nombre: 'Film DTF',
  unidad: 'm',
  costo: 2.15,
  stock: 18,
};
const q: ConsultaTabla = {
  page: 3,
  pageSize: 8,
  periodo: 'mes-actual',
  sortBy: 'fecha',
  sortDir: 'desc',
  search: 'DTF',
  filtros: { proveedorId: 'p', estado: 'Registrada', condicion: 'Credito30' },
};
const raiz = origenApi + '/api/v1/';
describe('Líneas de compra e insumos', () => {
  it('envía un solo identificador por línea y redondea antes de sumar', () => {
    const l = new LineasCosto();
    expect(l.guardar(articulo, 2, 12.15)).toBe('');
    expect(l.guardar(film, 1.5, 2.15)).toBe('');
    expect(l.total()).toBe(27.53);
    expect(l.items()).toEqual([
      { productoId: 'p1', tipo: 'Producto', cantidad: 2, costoUnitario: 12.15 },
      { materiaPrimaId: 'm1', tipo: 'MateriaPrima', cantidad: 1.5, costoUnitario: 2.15 },
    ]);
  });
  it('permite editar una cantidad sin repetir el artículo', () => {
    const l = new LineasCosto();
    l.guardar(film, 2, 2);
    expect(l.guardar(film, 3, 2)).toContain('ya está');
    expect(l.total()).toBe(4);
    l.guardar(film, 3, 2, film.id);
    expect(l.total()).toBe(6);
    l.quitar(film.id);
    expect(l.valida()).toBe(false);
  });
  it('distingue unidades enteras de cantidades fraccionarias', () => {
    expect(validarCantidad(1.25, 'und')).toBe(false);
    expect(validarCantidad(1.25, 'kg')).toBe(true);
    for (const n of [-1, 0, NaN, 0.001, Infinity]) expect(validarCantidad(n, 'g')).toBe(false);
    expect(validarCantidad(2147483648, 'und')).toBe(false);
  });
  it('descarta importes inválidos o que se redondean a cero', () => {
    const l = new LineasCosto();
    for (const n of [0, 0.01, -1, 1.234, NaN]) expect(l.guardar(film, 0.01, n)).toBeTruthy();
    expect(l.valida()).toBe(false);
  });
  it('valora el insumo de la receta al costo del catálogo y excluye productos finales', () => {
    const l = new LineasCosto(true);
    expect(l.guardar(articulo, 2, 1)).toBeTruthy();
    l.guardar(film, 3, 100);
    expect(l.total()).toBe(6.45);
    expect(l.insumos()).toEqual([{ materiaPrimaId: 'm1', cantidad: 3 }]);
  });
  it('impide guardar mientras queda una línea por aplicar', () => {
    const l = new LineasCosto();
    l.guardar(film, 1, 2);
    l.pendiente.set(true);
    expect(l.valida()).toBe(false);
    l.pendiente.set(false);
    expect(l.valida()).toBe(true);
  });
  it('desglosa el IGV sin incrementar el total registrado', () => {
    expect(resumenCompra(118)).toMatchObject({
      baseImponible: 100,
      igv: 18,
      total: 118,
      preciosConIgv: true,
    });
  });
});
describe('Filtros y rutas de abastecimiento', () => {
  it('mantiene las condiciones al exportar sin paginar', () => {
    expect(consultaCompras(q)).toMatchObject({ ...q.filtros, page: 3, periodo: 'mes-actual' });
    const informe = consultaCompras(q, true);
    expect(informe).toMatchObject({ ...q.filtros, sortDir: 'desc', search: 'DTF' });
    expect(informe).not.toHaveProperty('page');
    expect(informe).not.toHaveProperty('pageSize');
  });
  it('respeta las fechas de vencimiento explícitas', () => {
    const pagos = consultaPagos({ ...q, filtros: { desde: '2026-01-01', estado: 'Vencida' } });
    expect(pagos.periodo).toBeUndefined();
    expect(pagos.estado).toBe('Vencida');
    expect(fechaRegistro('2026-01-01')).toBe('2026-01-01T00:00:00-05:00');
  });
  it('conserva el filtro negativo de stock y los archivados', () => {
    expect(
      consultaMaterias({ ...q, filtros: { bajoMinimo: 'no', unidad: 'kg', estado: 'Archivado' } }, true),
    ).toMatchObject({ bajoMinimo: false, unidad: 'kg', estado: 'Archivado' });
    expect(consultaMaterias(q).bajoMinimo).toBeUndefined();
  });
  it('distingue estados y relaciones de recetas y lotes', () => {
    const filtros = { productoId: 'a', recetaId: 'b', estado: 'EnProceso' };
    expect(consultaRecetas({ ...q, filtros })).toMatchObject({ productoId: 'a', estado: undefined });
    expect(consultaLotes({ ...q, filtros })).toMatchObject(filtros);
  });
  it('carga las ocho vistas mediante rutas independientes', () => {
    const rutas = [...rutasCompras, ...rutasProduccion];
    expect(new Set(rutas.map((r) => r.path)).size).toBe(8);
    expect(rutas.every((r) => r.loadComponent && r.path?.startsWith('negocio/'))).toBe(true);
  });
});

describe('Registro y cierre', () => {
  let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([interceptorErrores])),
        provideHttpClientTesting(),
        provideApi({ basePath: origenApi }),
        provideRouter([]),
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => {
    http.verify();
    vi.restoreAllMocks();
  });
  function inicio() {
    const vista = TestBed.createComponent(FormularioCompraComponent);
    vista.detectChanges();
    TestBed.tick();
    const vacia = { page: 1, totalPages: 1, items: [] };
    for (const recurso of ['proveedores', 'productos', 'materias-primas'])
      http.expectOne((r) => r.url === raiz + recurso).flush(vacia);
    http
      .expectOne((r) => r.url === raiz + 'cuentas')
      .flush({ ...vacia, items: [{ id: 'bcp', nombre: 'BCP', saldo: 100 }] });
    const c = vista.componentInstance;
    c.formulario.patchValue({
      proveedorId: 'proveedor',
      condicion: 'Contado',
      cuentaId: 'bcp',
      comprobante: ' F001-001 ',
      fecha: '2026-12-20',
    });
    c.lineas.guardar(articulo, 1, 150);
    TestBed.tick();
    return c;
  }
  it('acepta proveedores sin RUC y rechaza un número incompleto', () => {
    const config = TestBed.createComponent(ProveedoresComponent).componentInstance.config;
    const formulario = crearFormulario(config.campos, { razonSocial: 'Taller' });
    const ruc = formulario.controls['ruc'];
    ruc.setValue('1234');
    expect(ruc.hasError('ruc')).toBe(true);
    ruc.setValue('20123456789');
    expect(ruc.valid).toBe(true);
    ruc.setValue('');
    expect(formulario.valid).toBe(true);
    config.guardar(formulario.getRawValue(), undefined, new HttpContext()).subscribe();
    const alta = http.expectOne(raiz + 'proveedores');
    expect(alta.request.body).toMatchObject({ razonSocial: 'Taller', ruc: null });
    alta.flush({ id: 'p', razonSocial: 'Taller', ruc: null });
  });
  it('bloquea el contado con saldo insuficiente', () => {
    const c = inicio();
    expect(c.insuficiente()).toBe(true);
    c.guardar();
    http.expectNone(raiz + 'compras');
  });
  it('quita la cuenta al pasar a crédito, calcula el vencimiento y evita el doble envío', () => {
    const navegar = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const c = inicio();
    c.formulario.patchValue({ condicion: 'Credito15' });
    TestBed.tick();
    expect(c.insuficiente()).toBe(false);
    expect(c.vence()).toBe(fechaCorta('2027-01-04'));
    c.guardar();
    c.guardar();
    const r = http.expectOne({ method: 'POST', url: raiz + 'compras' });
    expect(r.request.body).toMatchObject({
      comprobante: 'F001-001',
      condicion: 'Credito15',
      cuentaId: null,
      items: c.lineas.items(),
    });
    r.flush({ id: 'compra1' });
    expect(navegar).toHaveBeenCalledOnce();
  });
  it('admite pagar el saldo exacto y propaga los errores de la API al campo del comprobante', () => {
    const c = inicio();
    c.lineas.guardar(articulo, 1, 100, articulo.id);
    c.guardar();
    const r = http.expectOne(raiz + 'compras');
    expect(r.request.body.cuentaId).toBe('bcp');
    r.flush(
      { errors: { Comprobante: ['Comprobante repetido.'] } },
      { status: 400, statusText: 'Bad Request' },
    );
    expect(c.formulario.controls['comprobante'].getError('servidor')).toBe('Comprobante repetido.');
  });
  it('vuelve a validar stock y mínimo al cambiar la unidad de medida', () => {
    const c = TestBed.createComponent(MateriasPrimasComponent);
    TestBed.tick();
    http.expectOne((r) => r.url === raiz + 'proveedores').flush({ items: [], page: 1, totalPages: 0 });
    const f = crearFormulario(c.componentInstance.config().campos);
    f.patchValue({ stock: 1.25, stockMinimo: 0.5 });
    expect(f.controls['stock'].hasError('entero')).toBe(true);
    f.patchValue({ unidad: 'm' });
    expect(f.controls['stock'].valid && f.controls['stockMinimo'].valid).toBe(true);
  });
  it('exige el motivo al perder unidades y envía la versión del lote', () => {
    const resultado = TestBed.runInInjectionContext(() => new ResultadoProduccion(10));
    resultado.formulario.patchValue({ unidadesObtenidas: 9, desperdicio: 1 });
    expect(resultado.preparar(10)).toBeNull();
    resultado.formulario.patchValue({ motivo: ' Prenda dañada ' });
    expect(resultado.preparar(10, 'v1')).toEqual({
      unidadesObtenidas: 9,
      desperdicio: 1,
      motivo: 'Prenda dañada',
      rowVersion: 'v1',
    });
  });
  it('rechaza desperdicio superior a lo planificado y producción nula sin justificación', () => {
    const resultado = TestBed.runInInjectionContext(() => new ResultadoProduccion());
    resultado.formulario.patchValue({ unidadesObtenidas: 0 });
    expect(resultado.preparar(5)).toBeNull();
    resultado.formulario.patchValue({ motivo: 'Fallo de máquina', desperdicio: 6 });
    expect(resultado.preparar(5)).toBeNull();
    resultado.formulario.patchValue({ desperdicio: 5 });
    expect(resultado.preparar(5)?.unidadesObtenidas).toBe(0);
  });
});
