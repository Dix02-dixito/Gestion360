import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { firstValueFrom, of, Subject, throwError } from 'rxjs';
import { vi } from 'vitest';
import { origenApi } from '@entornos/environment';
import { provideApi } from '@app/nucleo/api/provide-api';
import { ProductoDto } from '@app/nucleo/api/model/productoDto';
import { interceptorErrores } from '@app/nucleo/autenticacion/interceptor-errores';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { consultaReactiva, todasLasPaginas } from '@app/nucleo/utilidades/consulta';
import {
  consultaProductos,
  consultaMovimientos,
  rentabilidad,
  proyectarStock,
  etiquetaPeriodo,
} from '@app/nucleo/utilidades/inventario';
import { ConsultaTabla } from '@app/compartido/modelos/pagina-resultado';
import { crearFormulario } from '@app/compartido/modelos/campo';
import { actual } from '@app/nucleo/estado/navegacion';
import { datosProducto, existencias, precios } from './formulario-producto/campos-producto';
import { AjustesInventarioComponent } from './ajustes-inventario/ajustes-inventario.component';
import { FormularioProductoComponent } from './formulario-producto/formulario-producto.component';
import { rutasInventario } from './inventario.routes';

const producto: ProductoDto = {
  id: 'p1',
  sku: 'ATK-01',
  nombre: 'Teclado ATK',
  categoria: 'Teclados',
  categoriaId: 'c1',
  stock: 3,
  stockInicial: 10,
  stockMinimo: 2,
  costo: 8,
  precio: 10,
  situacion: 'Normal',
  valorInventario: 24,
  estado: 'Activo',
  rowVersion: 'original',
};
const consulta: ConsultaTabla = {
  page: 2,
  pageSize: 8,
  search: 'ATK',
  sortBy: 'nombre',
  sortDir: 'desc',
  filtros: { categoriaId: 'c1', situacion: 'StockBajo', estado: 'Activo' },
  periodo: 'mes-actual',
};
const raiz = origenApi + '/api/v1/';
describe('Reglas de inventario', () => {
  it('calcula el margen sobre el precio, sin restar decimales en punto flotante', () => {
    expect(rentabilidad(0.1, 0.3).ganancia).toBe(0.2);
    expect(rentabilidad(25.5, 42.5)).toEqual({ ganancia: 17, margen: 40, viable: true });
    expect(rentabilidad(11, 10).viable).toBe(false);
    expect(rentabilidad(0, 0).margen).toBe(0);
  });
  it('impide los importes con más de dos decimales y el precio igual al costo', () => {
    const f = crearFormulario(precios);
    f.setValue({ costo: 12, precio: 12 });
    expect(f.controls['precio'].hasError('precio')).toBe(true);
    f.patchValue({ precio: 12.501 });
    expect(f.controls['precio'].hasError('decimales')).toBe(true);
    f.patchValue({ precio: 12.51 });
    expect(f.valid).toBe(true);
  });
  it('valida cantidades enteras, admite agotar stock y evita desbordar un Int32', () => {
    expect(proyectarStock(5, 5, false)).toBe(0);
    expect(proyectarStock(5, 2, true)).toBe(7);
    for (const n of [-1, 0, 1.5, 6, NaN]) expect(proyectarStock(5, n, false)).toBeNull();
    expect(proyectarStock(2147483647, 1, true)).toBeNull();
    const f = crearFormulario(existencias(false));
    f.patchValue({ stockInicial: 1.2 });
    expect(f.invalid).toBe(true);
  });
  it('al editar conserva la versión del producto y omite el stock inicial', () => {
    const valores = {
      nombre: ' ATK ',
      sku: ' atk-02 ',
      categoriaId: 'c1',
      precio: 18,
      costo: 12,
      stockInicial: 90,
      stockMinimo: 7,
    };
    expect(datosProducto(valores)).toMatchObject({ nombre: 'ATK', sku: 'ATK-02', stockInicial: 90 });
    const actualizacion = datosProducto(valores, producto);
    expect(actualizacion.rowVersion).toBe(producto.rowVersion);
    expect(actualizacion).not.toHaveProperty('stockInicial');
  });
  it('exporta la consulta de productos con los mismos filtros y sin los límites de página', () => {
    const listado = consultaProductos(consulta);
    expect(listado).toMatchObject({ ...consulta.filtros, search: 'ATK', page: 2, pageSize: 8 });
    const informe = consultaProductos(consulta, true);
    expect(informe).not.toHaveProperty('page');
    expect(informe).not.toHaveProperty('pageSize');
    expect({ ...informe, page: 2, pageSize: 8 }).toEqual(listado);
  });
  it('las fechas de movimientos sustituyen al período y conservan el producto de la ficha', () => {
    expect(consultaMovimientos(consulta).periodo).toBe('mes-actual');
    const rango = consultaMovimientos(
      { ...consulta, filtros: { desde: '2026-11-01', tipo: 'SalidaVenta', productoId: 'otro' } },
      'p1',
      true,
    );
    expect(rango).toMatchObject({
      productoId: 'p1',
      desde: '2026-11-01',
      tipo: 'SalidaVenta',
      periodo: undefined,
    });
    expect(rango).not.toHaveProperty('page');
  });
  it('reúne todas las páginas de selectores, incluso con más de cien elementos', async () => {
    const resultado = await firstValueFrom(
      todasLasPaginas((page) => of({ items: [page], totalPages: 3, page, pageSize: 1, totalItems: 3 })),
    );
    expect(resultado).toEqual([1, 2, 3]);
  });
  it('mantiene las fechas semanales en el día y mes de Lima', () => {
    expect(etiquetaPeriodo('2026-01-01')).toMatch(/1.*ene/i);
    expect(etiquetaPeriodo('2026-12')).toMatch(/^Dic/);
  });
  it('resuelve nuevo antes de :id y mantiene abierto el menú de productos', () => {
    const rutas = rutasInventario.map((r) => r.path);
    expect(rutas.length).toBe(9);
    expect(rutas.indexOf('negocio/productos/nuevo')).toBeLessThan(
      rutas.indexOf('negocio/productos/:id'),
    );
    for (const ruta of ['nuevo', 'p1', 'p1/editar'])
      expect(actual('/negocio/productos/' + ruta)?.ruta).toBe('/negocio/productos');
  });
});
describe('Conexión del inventario con la API', () => {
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
  afterEach(() => http.verify());
  it('descarta una consulta obsoleta y reintenta la consulta que falló', () => {
    const clave = signal(1);
    const anterior = new Subject<string>();
    let intentos = 0;
    const estado = TestBed.runInInjectionContext(() =>
      consultaReactiva(clave, (n) =>
        n === 1
          ? anterior
          : ++intentos === 1
            ? throwError(() => new Error('Sin conexión'))
            : of('Actual'),
      ),
    );
    TestBed.tick();
    expect(anterior.observed).toBe(true);
    clave.set(2);
    TestBed.tick();
    expect(anterior.observed).toBe(false);
    expect(estado.fallo()).toBe(true);
    estado.recargar();
    TestBed.tick();
    expect(estado.datos()).toBe('Actual');
  });
  function ajuste() {
    const vista = TestBed.createComponent(AjustesInventarioComponent);
    vista.detectChanges();
    TestBed.tick();
    http
      .expectOne((r) => r.url === raiz + 'productos' && r.params.get('estado') === 'Activo')
      .flush({ items: [producto], page: 1, pageSize: 100, totalItems: 1, totalPages: 1 });
    TestBed.tick();
    const c = vista.componentInstance;
    c.direccion.set('disminuir');
    c.formulario.setValue({
      productoId: producto.id,
      cantidad: 3,
      motivo: 'ConteoFisico',
      observacion: ' Conteo ',
    });
    return c;
  }
  it('bloquea una salida mayor al saldo antes de pedir confirmación', async () => {
    const confirmar = vi.spyOn(TestBed.inject(ServicioModal), 'confirmar').mockResolvedValue(true);
    const c = ajuste();
    c.formulario.patchValue({ cantidad: 4 });
    await c.guardar();
    expect(c.insuficiente()).toBe(true);
    expect(confirmar).not.toHaveBeenCalled();
    http.expectNone(raiz + 'inventario/ajustes');
  });
  it('no registra un ajuste cancelado', async () => {
    vi.spyOn(TestBed.inject(ServicioModal), 'confirmar').mockResolvedValue(false);
    const c = ajuste();
    expect(c.nuevo()).toBe(0);
    await c.guardar();
    http.expectNone(raiz + 'inventario/ajustes');
  });
  it('envía una sola operación con versión y evita reenviar tras un conflicto', async () => {
    vi.spyOn(TestBed.inject(ServicioModal), 'confirmar').mockResolvedValue(true);
    const c = ajuste();
    await Promise.all([c.guardar(), c.guardar()]);
    const peticion = http.expectOne(raiz + 'inventario/ajustes');
    expect(peticion.request.method).toBe('POST');
    expect(peticion.request.body).toEqual({
      productoId: 'p1',
      aumentar: false,
      cantidad: 3,
      motivo: 'ConteoFisico',
      observacion: 'Conteo',
      rowVersion: 'original',
    });
    peticion.flush({ detail: 'El producto cambió.' }, { status: 409, statusText: 'Conflict' });
    expect(c.accion.conflicto()).toBe(true);
    await c.guardar();
    http.expectNone(raiz + 'inventario/ajustes');
  });
  it('propone el mínimo del negocio y marca un SKU duplicado en el campo', () => {
    const navegar = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const vista = TestBed.createComponent(FormularioProductoComponent);
    vista.detectChanges();
    TestBed.tick();
    const c = vista.componentInstance;
    http
      .expectOne((r) => r.url === raiz + 'categorias')
      .flush({ items: [{ id: 'c1', nombre: 'Teclados' }], page: 1, totalPages: 1 });
    http.expectOne((r) => r.url === raiz + 'proveedores').flush({ items: [], page: 1, totalPages: 0 });
    http.expectOne(raiz + 'negocio').flush({ stockMinimoPorDefecto: 7 });
    TestBed.tick();
    expect(c.formulario.controls['stockMinimo'].value).toBe(7);
    c.formulario.patchValue({
      nombre: producto.nombre,
      sku: 'atk-01',
      categoriaId: 'c1',
      precio: 10,
      costo: 8,
    });
    c.formulario.patchValue({ costo: 10 });
    expect(c.formulario.invalid).toBe(true);
    c.formulario.patchValue({ costo: 8 });
    c.guardar();
    const peticion = http.expectOne(raiz + 'productos');
    expect(peticion.request.body.sku).toBe('ATK-01');
    peticion.flush(
      { errors: { Sku: ['El SKU ya está registrado.'] } },
      { status: 400, statusText: 'Bad Request' },
    );
    expect(c.formulario.controls['sku'].getError('servidor')).toBe('El SKU ya está registrado.');
    expect(navegar).not.toHaveBeenCalled();
  });
});
