import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { origenApi } from '@entornos/environment';
import { provideApi } from '@app/nucleo/api/provide-api';
import { interceptorErrores } from '@app/nucleo/autenticacion/interceptor-errores';
import { ConsultaTabla } from '@app/compartido/modelos/pagina-resultado';
import {
  advertenciaAnulacion,
  arqueo,
  consultaCaja,
  consultaCategorias,
  consultaCierres,
  consultaProductosAbc,
  saldoPrevisto,
} from '@app/nucleo/utilidades/finanzas';
import { comprobanteValido } from '@app/nucleo/utilidades/comprobantes';
import { IngresosEgresosComponent } from './ingresos-egresos/ingresos-egresos.component';
import { ReportesFinancierosComponent } from './reportes-financieros/reportes-financieros.component';
import { rutasFinanzas } from './finanzas.routes';

const raiz = origenApi + '/api/v1/';
const consulta: ConsultaTabla = {
  page: 3,
  pageSize: 8,
  periodo: 'mes-actual',
  sortBy: 'monto',
  sortDir: 'desc',
  search: 'local',
  filtros: {
    cuentaId: 'bcp',
    categoriaId: 'renta',
    tipo: 'Egreso',
    origen: 'Manual',
    estado: 'Vigente',
    recurrente: 'no',
  },
};
describe('Caja del negocio', () => {
  it('registra sobrante, faltante y coincidencia hasta el céntimo', () => {
    expect(arqueo(10.05, 10.06)).toMatchObject({ diferencia: 0.01, concepto: 'Sobrante' });
    expect(arqueo(0.3, 0.1)).toMatchObject({ diferencia: -0.2, concepto: 'Faltante' });
    expect(arqueo(0, 0).concepto).toBe('Caja cuadrada');
  });
  it('proyecta ingresos y egresos sin arrastrar decimales binarios', () => {
    expect(saldoPrevisto(0.2, 0.1, 'Ingreso')).toBe(0.3);
    expect(saldoPrevisto(0.3, 0.2, 'Egreso')).toBe(0.1);
    expect(saldoPrevisto(200, 200.01, 'Egreso')).toBe(-0.01);
  });
  it('protege los documentos de origen, las reversiones y los movimientos anulados', () => {
    for (const origen of ['Compra', 'Cobro', 'Devolucion', 'Anulacion'] as const)
      expect(advertenciaAnulacion({ origen, estado: 'Vigente', recurrente: false })).toBe('');
    for (const estado of ['Anulado', 'Reversion'] as const)
      expect(advertenciaAnulacion({ origen: 'Manual', estado, recurrente: false })).toBe('');
  });
  it('advierte sobre los efectos de anular una transferencia, un abono y una programación', () => {
    const vigente = { estado: 'Vigente', recurrente: false } as const;
    expect(advertenciaAnulacion({ ...vigente, origen: 'Transferencia' })).toContain('dos cuentas');
    expect(advertenciaAnulacion({ ...vigente, origen: 'PagoProveedor' })).toContain('deuda');
    expect(advertenciaAnulacion({ ...vigente, origen: 'Manual', recurrente: true })).toContain(
      'detendrán',
    );
  });
  it('rechaza archivos vacíos, incompatibles o de más de 5 MiB', () => {
    const archivo = (bytes: number, type = 'application/pdf') =>
      new File([new Uint8Array(bytes)], 'comprobante', { type });
    expect(comprobanteValido(archivo(0))).toBe(false);
    expect(comprobanteValido(archivo(5 * 1024 * 1024))).toBe(true);
    expect(comprobanteValido(archivo(5 * 1024 * 1024 + 1))).toBe(false);
    expect(comprobanteValido(archivo(10, 'text/html'))).toBe(false);
  });
});
describe('Listados y exportaciones de finanzas', () => {
  it('conserva filtros, búsqueda y orden al exportar sin paginación', () => {
    const q = consultaCaja(consulta, true);
    expect(q).toMatchObject({
      ...consulta.filtros,
      periodo: 'mes-actual',
      search: 'local',
      sortBy: 'monto',
      sortDir: 'desc',
      recurrente: false,
    });
    expect(q).not.toHaveProperty('page');
    expect(q).not.toHaveProperty('pageSize');
    expect(consultaCaja(consulta)).toEqual({ ...q, page: 3, pageSize: 8 });
  });
  it('prioriza las fechas explícitas en el historial de cierres y las recomendaciones', () => {
    const q = {
      ...consulta,
      filtros: {
        desde: '2026-01-01',
        hasta: '2026-01-31',
        cuentaId: 'caja',
        clasificacion: 'A',
        categoriaId: 'teclados',
      },
    };
    expect(consultaCierres(q)).toMatchObject({
      desde: q.filtros.desde,
      hasta: q.filtros.hasta,
      cuentaId: 'caja',
      periodo: undefined,
    });
    expect(consultaProductosAbc(q, true)).toMatchObject({
      clasificacion: 'A',
      categoriaId: 'teclados',
      periodo: undefined,
    });
    expect(consultaProductosAbc(q, true)).not.toHaveProperty('page');
  });
  it('separa el estado de la categoría del estado del movimiento', () => {
    expect(consultaCategorias(consulta)).toMatchObject({ tipo: 'Egreso', estado: undefined });
    expect(consultaCategorias({ ...consulta, filtros: { estado: 'Archivado' } }).estado).toBe(
      'Archivado',
    );
  });
  it('define las cinco rutas de carga diferida', () => {
    expect(rutasFinanzas.map((r) => r.path)).toEqual([
      'negocio/caja',
      'negocio/finanzas',
      'negocio/categorias-financieras',
      'negocio/reportes',
      'negocio/rendimiento',
    ]);
    expect(rutasFinanzas.every((r) => !!r.loadComponent)).toBe(true);
  });
});

describe('Integración con el cliente generado', () => {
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
  function inicio() {
    const vista = TestBed.createComponent(IngresosEgresosComponent);
    TestBed.tick();
    const pagina = { page: 1, totalPages: 1, pageSize: 100, totalItems: 1 };
    http
      .expectOne((r) => r.url === raiz + 'cuentas' && r.params.get('espacio') === 'Negocio')
      .flush({ ...pagina, items: [{ id: 'efectivo', nombre: 'Caja', saldo: 100, rowVersion: 'v1' }] });
    http
      .expectOne((r) => r.url === raiz + 'finanzas/categorias' && r.params.get('estado') === 'Activo')
      .flush({
        ...pagina,
        items: [
          { id: 'renta', tipo: 'Egreso', nombre: 'Renta' },
          { id: 'servicio', tipo: 'Ingreso', nombre: 'Servicios' },
        ],
      });
    const c = vista.componentInstance;
    c.cambiar('Egreso');
    c.formulario.patchValue({
      cuentaId: 'efectivo',
      descripcion: ' Alquiler ',
      categoriaId: 'renta',
      monto: 50,
      fecha: '2025-10-01',
      recurrente: true,
    });
    return c;
  }
  it('limpia la categoría al cambiar el sentido del movimiento', () => {
    const c = inicio();
    expect(c.disponibles().map((d) => d.id)).toEqual(['renta']);
    c.cambiar('Ingreso');
    expect(c.formulario.controls['categoriaId'].value).toBe('');
    expect(c.disponibles().map((d) => d.id)).toEqual(['servicio']);
    c.guardar();
    http.expectNone(raiz + 'finanzas/movimientos');
  });
  it('bloquea montos inválidos, saldo insuficiente y fecha futura antes del envío', () => {
    const c = inicio();
    c.formulario.patchValue({ monto: 100.01 });
    expect(c.resumen().insuficiente).toBe(true);
    c.guardar();
    for (const monto of [-1, 0, 0.001]) {
      c.formulario.patchValue({ monto });
      expect(c.formulario.invalid).toBe(true);
      c.guardar();
    }
    c.formulario.patchValue({ monto: 1, fecha: '9999-12-31' });
    expect(c.formulario.controls['fecha'].hasError('futura')).toBe(true);
    c.guardar();
    http.expectNone(raiz + 'finanzas/movimientos');
  });
  it('envía una sola operación, incluye versión, recurrencia y zona de Lima y conserva los datos ante un conflicto', () => {
    const c = inicio();
    c.guardar();
    c.guardar();
    const r = http.expectOne({ method: 'POST', url: raiz + 'finanzas/movimientos' });
    expect(r.request.body).toMatchObject({
      cuentaId: 'efectivo',
      rowVersion: 'v1',
      monto: 50,
      tipo: 'Egreso',
      categoriaId: 'renta',
      descripcion: 'Alquiler',
      fecha: '2025-10-01T00:00:00-05:00',
      recurrente: true,
    });
    r.flush({ detail: 'El saldo cambió.' }, { status: 409, statusText: 'Conflict' });
    expect(c.accion.conflicto()).toBe(true);
    expect(c.formulario.controls['monto'].value).toBe(50);
    c.guardar();
    http.expectNone(raiz + 'finanzas/movimientos');
  });
  it('cancela los informes anteriores al cambiar el período y conserva el signo de la ganancia', () => {
    const vista = TestBed.createComponent(ReportesFinancierosComponent);
    TestBed.tick();
    const c = vista.componentInstance;
    const anteriores = http.match(
      (r) => r.url.startsWith(raiz + 'reportes/') && r.params.get('periodo') === 'mes-actual',
    );
    expect(anteriores).toHaveLength(4);
    c.periodo.set({ id: 'ultimos-6-meses', nombre: 'Últimos 6 meses' });
    TestBed.tick();
    expect(anteriores.every((r) => r.cancelled)).toBe(true);
    const actuales = http.match((r) => r.params.get('periodo') === 'ultimos-6-meses');
    expect(actuales).toHaveLength(4);
    for (const r of actuales) {
      if (r.request.url.endsWith('estado-resultados'))
        r.flush({ gananciaNeta: -45, gastosPorCategoria: [] });
      else
        r.flush({
          page: 1,
          totalPages: 1,
          items: r.request.url.endsWith('comparativo-mensual')
            ? [{ mes: '2026-01', ingresos: 5, egresos: 50, gananciaNeta: -45 }]
            : [],
        });
    }
    expect(c.comparativo()).toMatchObject({
      tipo: 'combinado',
      series: [{ valores: [5] }, { valores: [50] }, { tipo: 'linea', valores: [-45] }],
    });
  });
});
