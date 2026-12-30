import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { origenApi } from '@entornos/environment';
import { provideApi } from '@app/nucleo/api/provide-api';
import { ProductoDto } from '@app/nucleo/api/model/productoDto';
import { PedidoDto } from '@app/nucleo/api/model/pedidoDto';
import { interceptorErrores } from '@app/nucleo/autenticacion/interceptor-errores';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { ServicioPedidos } from '@app/nucleo/servicios/servicio-pedidos';
import { Carrito } from '@app/compartido/modelos/carrito';
import { ConsultaTabla } from '@app/compartido/modelos/pagina-resultado';
import {
  calcularVenta,
  consultaPedidos,
  consultaVentas,
  consultaCobros,
  consultaDevoluciones,
  deuda,
  disponibleParaDevolver,
  finDiaLima,
  liquidacion,
  siguiente,
} from '@app/nucleo/utilidades/comercio';
import { rutasVentas } from './ventas.routes';

const producto: ProductoDto = {
  id: 'p1',
  sku: 'ATK-01',
  nombre: 'ATK Phantom',
  categoria: 'Mouses',
  categoriaId: 'c1',
  stock: 3,
  stockInicial: 10,
  stockMinimo: 2,
  costo: 109,
  precio: 219.9,
  situacion: 'Normal',
  valorInventario: 327,
  estado: 'Activo',
  rowVersion: 'v1',
};
const pedido: PedidoDto = {
  id: 'pedido1',
  numero: 'P-100',
  clienteId: 'cliente1',
  cliente: 'Arena Lima',
  canal: 'WhatsApp',
  fecha: '2025-04-02T19:00:00Z',
  fechaEntrega: '2025-04-03T19:00:00Z',
  estado: 'Pendiente',
  total: 219.9,
  anticipo: 100,
  saldoPendiente: 119.9,
  rowVersion: 'v1',
  items: [],
  historial: [],
  cobros: [],
};
const consulta: ConsultaTabla = {
  page: 2,
  pageSize: 8,
  search: 'Arena',
  sortBy: 'fecha',
  sortDir: 'desc',
  filtros: { clienteId: 'cliente1', estado: 'Parcial', metodo: 'Yape' },
  periodo: 'mes-actual',
};
describe('Carrito y cobro en el punto de venta', () => {
  it('agrupa líneas por producto y limita la cantidad al stock', () => {
    const c = new Carrito();
    c.agregar(producto);
    c.agregar(producto, 2);
    c.agregar(producto);
    c.fijar(producto, 4);
    expect(c.items()).toEqual([{ productoId: 'p1', cantidad: 3 }]);
    expect(c.subtotal()).toBe(659.7);
    expect(c.admite(producto)).toBe(false);
    c.fijar(producto, 2);
    expect(c.admite(producto)).toBe(true);
    c.quitar('p1');
    expect(c.unidades()).toBe(0);
  });
  it('excluye los productos inactivos o agotados y las cantidades inválidas', () => {
    const c = new Carrito();
    for (const n of [-1, 0, 0.1, NaN, 4]) c.agregar(producto, n);
    c.agregar({ ...producto, estado: 'Inactivo' });
    c.agregar({ ...producto, stock: 0 });
    expect(c.lineas()).toHaveLength(0);
  });
  it('permite pedir más unidades de las disponibles y avisa de la reposición', () => {
    const c = new Carrito(false);
    c.agregar(producto, 4);
    expect(c.pendientes()).toBe(true);
    c.fijar(producto, 3);
    expect(c.pendientes()).toBe(false);
    c.vaciar();
    expect(c.subtotal()).toBe(0);
  });
  it('redondea en céntimos con el IGV incluido o adicional después del descuento', () => {
    expect(calcularVenta(219.9, 1.99, true)).toMatchObject({
      baseImponible: 184.67,
      igv: 33.24,
      total: 217.91,
    });
    expect(calcularVenta(10, 0.75, false)).toMatchObject({
      baseImponible: 9.25,
      igv: 1.67,
      total: 10.92,
    });
    expect(calcularVenta(0.3, 0.1, true).total).toBe(0.2);
  });
  it('acepta el descuento total y rechaza descuentos negativos, excesivos o con milésimas', () => {
    expect(calcularVenta(10, 10, true)).toMatchObject({ valido: true, total: 0 });
    for (const n of [-1, 10.01, 0.001, NaN]) expect(calcularVenta(10, n, true).valido).toBe(false);
  });
  it('solo permite vuelto en efectivo', () => {
    expect(liquidacion(219.9, 220, 'Efectivo', false, false)).toEqual({
      saldo: 0,
      vuelto: 0.1,
      error: '',
    });
    expect(liquidacion(219.9, 220, 'Yape', true, true).error).toContain('efectivo');
    expect(liquidacion(10, -1, 'Efectivo', true, true).error).toBeTruthy();
  });
  it('exige cliente y permiso del negocio para dejar una deuda', () => {
    expect(liquidacion(100, 20, 'Plin', true, false).error).toContain('cliente');
    expect(liquidacion(100, 20, 'Plin', false, true).error).toContain('crédito');
    expect(liquidacion(100, 20, 'Plin', true, true)).toEqual({ saldo: 80, vuelto: 0, error: '' });
    expect(liquidacion(100, 100, 'Tarjeta', false, false).error).toBe('');
  });
});

describe('Consultas, cobros y devoluciones', () => {
  it('conserva los filtros, la búsqueda y el orden al exportar todas las ventas', () => {
    const tabla = consultaVentas(consulta);
    expect(tabla).toMatchObject({ ...consulta.filtros, page: 2, pageSize: 8, periodo: 'mes-actual' });
    const informe = consultaVentas(consulta, true);
    expect(informe).toMatchObject({
      ...consulta.filtros,
      search: 'Arena',
      sortDir: 'desc',
      sortBy: 'fecha',
    });
    expect(informe).not.toHaveProperty('page');
    expect(informe).not.toHaveProperty('pageSize');
  });
  it('usa las fechas explícitas en vez del periodo y filtra por documento o archivo', () => {
    const q = {
      ...consulta,
      filtros: { desde: '2026-01-01', canal: 'Tienda', archivados: 'si', documento: 'Pedido' },
    };
    expect(consultaPedidos(q)).toMatchObject({
      desde: '2026-01-01',
      periodo: undefined,
      canal: 'Tienda',
      archivados: true,
    });
    expect(consultaCobros(q).documento).toBe('Pedido');
    expect(consultaDevoluciones(q).archivados).toBe(true);
    expect(consultaPedidos(consulta).estado).toBeUndefined();
  });
  it('pasa el saldo y la versión del pedido al modal de cobro', () => {
    expect(deuda(pedido)).toMatchObject({
      documento: 'Pedido',
      documentoId: pedido.id,
      saldo: 119.9,
      rowVersion: 'v1',
      vencimiento: pedido.fechaEntrega,
    });
    expect(new Date(finDiaLima('2026-02-28')).toISOString()).toBe('2026-03-01T04:59:59.000Z');
  });
  it('descuenta las solicitudes activas y aprobadas sin contar otras líneas, rechazos ni la propia edición', () => {
    const anteriores = [
      { id: 'a', estado: 'Aprobada', cantidad: 2, productoId: 'p1' },
      { id: 'b', estado: 'Pendiente', cantidad: 1, productoId: 'p1' },
      { id: 'c', estado: 'EnRevision', cantidad: 1, productoId: 'p1' },
      { id: 'd', estado: 'Rechazada', cantidad: 3, productoId: 'p1' },
      { id: 'e', estado: 'Aprobada', cantidad: 2, productoId: 'p2' },
    ] as const;
    expect(disponibleParaDevolver(5, anteriores, 'p1')).toBe(1);
    expect(disponibleParaDevolver(5, anteriores, 'p1', 'b')).toBe(2);
    expect(disponibleParaDevolver(3, anteriores, 'p1')).toBe(0);
  });
  it('resuelve la creación de pedidos antes de la ruta de detalle y usa carga diferida', () => {
    const rutas = rutasVentas.map((r) => r.path);
    expect(rutas).toContain('negocio/pedidos/nuevo');
    expect(rutas.indexOf('negocio/pedidos/nuevo')).toBeLessThan(rutas.indexOf('negocio/pedidos/:id'));
    expect(new Set(rutas).size).toBe(10);
    expect(rutasVentas.every((r) => r.loadComponent)).toBe(true);
  });
});

describe('Transiciones de pedidos', () => {
  const url = origenApi + '/api/v1/pedidos/' + pedido.id;
  let servicio: ServicioPedidos;
  let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([interceptorErrores])),
        provideHttpClientTesting(),
        provideApi({ basePath: origenApi }),
        provideRouter([]),
        ServicioPedidos,
      ],
    });
    servicio = TestBed.inject(ServicioPedidos);
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => {
    http.verify();
    vi.restoreAllMocks();
  });
  it('envía un solo PATCH con el siguiente estado y la versión ante un doble clic', async () => {
    const resultado = servicio.avanzar(pedido);
    expect(servicio.ocupada()).toBe(true);
    expect(await servicio.avanzar(pedido)).toBeUndefined();
    const req = http.expectOne({ method: 'PATCH', url: url + '/estado' });
    expect(req.request.body).toEqual({ estado: 'EnPreparacion', rowVersion: 'v1' });
    req.flush({ ...pedido, estado: 'EnPreparacion', rowVersion: 'v2' });
    expect((await resultado)?.rowVersion).toBe('v2');
    expect(servicio.ocupada()).toBe(false);
  });
  it('respeta la secuencia y no envía cambios para un pedido cerrado', async () => {
    expect(siguiente).toEqual({
      Pendiente: 'EnPreparacion',
      EnPreparacion: 'Listo',
      Listo: 'Entregado',
    });
    await servicio.avanzar({ ...pedido, estado: 'Entregado' });
    await servicio.avanzar({ ...pedido, estado: 'Cancelado' });
    http.expectNone(url + '/estado');
  });
  it('omite la entrega y la cancelación si se cierra la confirmación', async () => {
    const confirmar = vi.spyOn(TestBed.inject(ServicioModal), 'confirmar').mockResolvedValue(false);
    await servicio.avanzar({ ...pedido, estado: 'Listo' });
    await servicio.cancelar(pedido);
    expect(confirmar).toHaveBeenCalledTimes(2);
    expect(confirmar.mock.calls[1][0].texto).toContain('devolución pendiente');
    http.expectNone(url + '/cancelar');
    http.expectNone(url + '/estado');
  });
  it('permite reintentar después de un conflicto de concurrencia', async () => {
    const resultado = servicio.avanzar(pedido);
    http
      .expectOne(url + '/estado')
      .flush({ detail: 'El pedido ha cambiado.' }, { status: 409, statusText: 'Conflict' });
    expect(await resultado).toBeUndefined();
    expect(servicio.error()).toBe('El pedido ha cambiado.');
    expect(servicio.ocupada()).toBe(false);
    const nuevo = servicio.avanzar({ ...pedido, rowVersion: 'v2' });
    const req = http.expectOne(url + '/estado');
    expect(req.request.body.rowVersion).toBe('v2');
    req.flush({ ...pedido, estado: 'EnPreparacion' });
    await nuevo;
    expect(servicio.error()).toBe('');
  });
});
