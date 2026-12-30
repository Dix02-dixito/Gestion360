import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { signal } from '@angular/core';
import { of, Subject, throwError } from 'rxjs';
import { origenApi } from '@entornos/environment';
import { provideApi } from '../nucleo/api/provide-api';
import { ServicioAutenticacion } from '../nucleo/autenticacion/servicio-autenticacion';
import { EstadoPeriodo } from '../nucleo/estado/estado-periodo';
import { EstadoEspacio } from '../nucleo/estado/estado-espacio';
import { ConfiguracionClientes } from '../nucleo/servicios/configuracion-clientes';
import { TablaDatosComponent } from './componentes/tabla-datos/tabla-datos.component';
import { ConsultaTabla, FuenteTabla, PaginaResultado } from './modelos/pagina-resultado';

interface Fila {
  id: string;
  nombre: string;
}
function resultado(nombre: string, page = 1): PaginaResultado<Fila> {
  return { items: [{ id: '1', nombre }], page, pageSize: 1, totalItems: 3, totalPages: 3 };
}

describe('Tabla en modo servidor', () => {
  const usuario = signal('a');
  const espacio = signal('negocio');
  function montar(fuente: FuenteTabla<Fila>) {
    const vista = TestBed.createComponent(TablaDatosComponent<Fila>);
    for (const [nombre, valor] of Object.entries({
      clave: 'clientes',
      titulo: 'Clientes',
      columnas: [{ clave: 'nombre', titulo: 'Nombre', ordenable: true }],
      tamano: 1,
      fuente,
    })) {
      vista.componentRef.setInput(nombre, valor);
    }
    vista.detectChanges();
    TestBed.tick();
    return vista;
  }
  beforeEach(() => {
    usuario.set('a');
    espacio.set('negocio');
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideApi({ basePath: origenApi }),
        { provide: ServicioAutenticacion, useValue: { id: usuario } },
        { provide: EstadoEspacio, useValue: { actual: espacio } },
      ],
    });
  });
  afterEach(() => TestBed.inject(HttpTestingController).verify());
  it('descarta la respuesta anterior al cambiar de búsqueda', () => {
    const anterior = new Subject<PaginaResultado<Fila>>();
    const vista = montar((q) => (q.search ? of(resultado('Vigente')) : anterior));
    const tabla = vista.componentInstance;
    expect(tabla.estado()).toBe('cargando');
    tabla.cambiar({ search: 'vigente' });
    TestBed.tick();
    anterior.next(resultado('Anterior'));
    expect(tabla.filas()[0].dato.nombre).toBe('Vigente');
    expect(anterior.observed).toBe(false);
  });
  it('conserva la consulta al volver y separa el estado por usuario y espacio', () => {
    const listar: FuenteTabla<Fila> = (q) => of(resultado('Lima', q.page));
    const primera = montar(listar);
    primera.componentInstance.cambiar({ page: 2, search: 'LAN', filtros: { tipo: 'Empresa' } });
    primera.destroy();
    const segunda = montar(listar).componentInstance;
    expect(segunda.consulta()).toMatchObject({ page: 2, search: 'LAN', filtros: { tipo: 'Empresa' } });
    espacio.set('personal');
    TestBed.tick();
    expect(segunda.consulta()).toMatchObject({ page: 1, filtros: {} });
    espacio.set('negocio');
    usuario.set('b');
    TestBed.tick();
    expect(segunda.consulta().search).toBeUndefined();
  });
  it('vuelve a la primera página al ordenar y pide nuevos datos al cambiar el periodo', () => {
    const llamadas: ConsultaTabla[] = [];
    const tabla = montar((q) => {
      llamadas.push(q);
      return of(resultado('Lima', q.page));
    }).componentInstance;
    tabla.cambiar({ page: 2 });
    TestBed.tick();
    tabla.ordenar('nombre');
    TestBed.tick();
    tabla.ordenar('nombre');
    TestBed.tick();
    const periodo = TestBed.inject(EstadoPeriodo);
    periodo.seleccionado.set(periodo.opciones[1]);
    TestBed.tick();
    expect(llamadas.map((q) => q.page)).toEqual([1, 2, 1, 1, 1]);
    expect(llamadas.at(-1)).toMatchObject({
      sortDir: 'desc',
      sortBy: 'nombre',
      periodo: 'mes-anterior',
    });
  });
  it('corrige el número de página al desaparecer su último registro', () => {
    const tabla = montar((q) => of(resultado('Lima', q.page))).componentInstance;
    tabla.cambiar({ page: 4 });
    TestBed.tick();
    expect(tabla.consulta().page).toBe(3);
    expect(tabla.pagina()?.page).toBe(3);
  });
  it('permite reintentar después de un error de red', () => {
    let falla = true;
    const tabla = montar(() =>
      falla ? throwError(() => new Error('Sin conexión')) : of(resultado('Lima')),
    ).componentInstance;
    expect(tabla.estado()).toBe('error');
    falla = false;
    tabla.recargar();
    TestBed.tick();
    expect(tabla.estado()).toBe('datos');
  });
  it('exporta la misma búsqueda, filtros y orden sin limitar las filas a la página visible', () => {
    const clientes = TestBed.inject(ConfiguracionClientes).crear();
    const q: ConsultaTabla = {
      page: 2,
      pageSize: 8,
      search: 'Club',
      sortBy: 'nombre',
      sortDir: 'asc',
      filtros: { estado: 'Activo', tipo: 'Empresa' },
      periodo: 'mes-actual',
    };
    clientes.listar(q).subscribe();
    clientes.exportar?.(q, 'xlsx').subscribe();
    const http = TestBed.inject(HttpTestingController);
    const consulta = http.expectOne((r) => r.url.endsWith('/clientes'));
    const archivo = http.expectOne((r) => r.url.endsWith('/clientes/exportar'));
    const params = archivo.request.params;
    for (const campo of ['search', 'sortBy', 'sortDir', 'estado', 'tipo']) {
      expect(params.get(campo)).toBe(consulta.request.params.get(campo));
      expect(params.has(campo)).toBe(true);
    }
    expect(params.get('formato')).toBe('xlsx');
    expect(params.has('page') || params.has('pageSize')).toBe(false);
    expect(archivo.request.responseType).toBe('blob');
    archivo.flush(new Blob(['datos']));
    consulta.flush({ items: [], page: 2, pageSize: 8, totalItems: 0, totalPages: 0 });
  });
});
