import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { vi } from 'vitest';
import { origenApi } from '@entornos/environment';
import { provideApi } from '@app/nucleo/api/provide-api';
import { NegocioDto } from '@app/nucleo/api/model/negocioDto';
import { PerfilDto } from '@app/nucleo/api/model/perfilDto';
import { destinoInicial } from '@app/nucleo/autenticacion/inicio';
import { interceptorErrores } from '@app/nucleo/autenticacion/interceptor-errores';
import { EstadoNotificaciones } from '@app/nucleo/estado/estado-notificaciones';
import { EstadoPerfil } from '@app/nucleo/estado/estado-perfil';
import { ConfiguracionInicialComponent } from './configuracion-inicial/configuracion-inicial.component';
import { SeleccionEspacioComponent } from './seleccion-espacio/seleccion-espacio.component';
import { PerfilComponent } from './perfil/perfil.component';
import { parametrosAvisos } from './notificaciones/notificaciones.component';
import { DatosPerfilComponent } from './datos-perfil/datos-perfil.component';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';

const raiz = origenApi + '/api/v1/';
const tienda: NegocioDto = {
  id: 'n',
  nombre: 'Tienda',
  ruc: '20601234565',
  moneda: 'PEN',
  preciosConIgv: true,
  stockMinimoPorDefecto: 2,
  alertas: true,
  ventasAlCredito: false,
  pasoCompletado: 1,
  rowVersion: 'uno',
};
const administrador: PerfilDto = {
  id: 'u',
  nombre: 'Jesús Rivera',
  correo: 'prueba@example.com',
  rol: 'Administrador',
  rowVersion: 'p1',
  preferencias: {
    notificaciones: true,
    idioma: 'es-PE',
    zonaHoraria: 'America/Lima',
    rowVersion: 'a1',
    espacioInicial: 'Negocio',
  },
};

describe('Acceso y configuración', () => {
  let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([interceptorErrores])),
        provideHttpClientTesting(),
        provideApi({ basePath: origenApi }),
        provideRouter([]),
        EstadoPerfil,
        EstadoNotificaciones,
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => {
    http.verify();
    localStorage.clear();
    sessionStorage.clear();
  });
  it('prioriza el asistente y conserva el destino de un enlace interno después de entrar', () => {
    expect(destinoInicial(false, null, '/perfil')).toBe('/configuracion-inicial');
    expect(destinoInicial(false, 'Personal', '/negocio/panel')).toBe('/configuracion-inicial');
    expect(destinoInicial(false, 'Personal', '/perfil')).toBe('/perfil');
    expect(destinoInicial(false, 'Personal', null)).toBe('/personal/panel');
    expect(destinoInicial(true, 'Negocio', '/personal/calendario?mes=4')).toBe(
      '/personal/calendario?mes=4',
    );
    expect(destinoInicial(true, null, null)).toBe('/seleccionar-espacio');
  });
  it('descarta direcciones externas y no vuelve recursivamente al inicio', () => {
    for (const ruta of ['//externo.example', 'https://externo.example', '/inicio', '/negocio-falso'])
      expect(destinoInicial(true, 'Personal', ruta)).toBe('/personal/panel');
  });
  it('guarda el inicio personal sin registrar un negocio ni un RUC', () => {
    const navegar = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const pagina = TestBed.createComponent(ConfiguracionInicialComponent).componentInstance;
    http
      .expectOne(raiz + 'negocio/setup-status')
      .flush({ pasoCompletado: 0, completo: false, siguientePaso: 1 });
    pagina.usarPersonal();
    http.expectOne(raiz + 'perfil').flush(administrador);
    const guardar = http.expectOne(raiz + 'perfil/preferencias');
    expect(guardar.request.body).toEqual({ espacioInicial: 'Personal', rowVersion: 'a1' });
    expect(navegar).not.toHaveBeenCalled();
    guardar.flush({ ...administrador.preferencias, espacioInicial: 'Personal' });
    http.expectNone(raiz + 'negocio');
    expect(navegar).toHaveBeenCalledWith('/personal/panel', { replaceUrl: true });
  });
  it('crea el negocio sin solicitar un registro inexistente y comprueba los once dígitos del RUC', () => {
    const vista = TestBed.createComponent(ConfiguracionInicialComponent);
    const pagina = vista.componentInstance;
    http
      .expectOne(raiz + 'negocio/setup-status')
      .flush({ pasoCompletado: 0, completo: false, siguientePaso: 1 });
    pagina.datos.patchValue({ nombre: tienda.nombre, ruc: '123' });
    pagina.guardar();
    http.expectNone(raiz + 'negocio');
    expect(pagina.datos.controls['ruc'].hasError('ruc')).toBe(true);
    pagina.datos.patchValue({ ruc: tienda.ruc ?? '' });
    pagina.guardar();
    const alta = http.expectOne(raiz + 'negocio');
    expect(alta.request.method).toBe('PUT');
    expect(alta.request.body).toMatchObject({ ruc: tienda.ruc, pasoCompletado: 1, moneda: 'PEN' });
    alta.flush(tienda);
    expect(pagina.paso()).toBe(1);
  });
  it('guarda y reanuda el asistente sin RUC', () => {
    const pagina = TestBed.createComponent(ConfiguracionInicialComponent).componentInstance;
    http
      .expectOne(raiz + 'negocio/setup-status')
      .flush({ pasoCompletado: 0, completo: false, siguientePaso: 1 });
    pagina.datos.patchValue({ nombre: tienda.nombre });
    pagina.guardar();
    const alta = http.expectOne(raiz + 'negocio');
    expect(alta.request.body.ruc).toBeNull();
    alta.flush({ ...tienda, ruc: null });
    const otra = TestBed.createComponent(ConfiguracionInicialComponent).componentInstance;
    http
      .expectOne(raiz + 'negocio/setup-status')
      .flush({ pasoCompletado: 1, completo: false, siguientePaso: 2 });
    http.expectOne(raiz + 'negocio').flush({ ...tienda, ruc: null });
    expect(otra.paso()).toBe(1);
    otra.guardar();
    const paso2 = http.expectOne(raiz + 'negocio');
    expect(paso2.request.body).toMatchObject({ ruc: null, pasoCompletado: 2 });
    paso2.flush({ ...tienda, ruc: null, pasoCompletado: 2 });
    expect(otra.paso()).toBe(2);
  });
  it('reanuda preferencias y conserva la versión al recibir un conflicto', () => {
    const pagina = TestBed.createComponent(ConfiguracionInicialComponent).componentInstance;
    http
      .expectOne(raiz + 'negocio/setup-status')
      .flush({ pasoCompletado: 1, completo: false, siguientePaso: 2 });
    http.expectOne(raiz + 'negocio').flush(tienda);
    expect(pagina.paso()).toBe(1);
    pagina.preferencias.patchValue({ stockMinimoPorDefecto: 0, preciosConIgv: false });
    pagina.guardar();
    const edicion = http.expectOne(raiz + 'negocio');
    expect(edicion.request.body).toMatchObject({
      rowVersion: 'uno',
      pasoCompletado: 2,
      stockMinimoPorDefecto: 0,
      preciosConIgv: false,
    });
    edicion.flush({ detail: 'Se modificó el negocio.' }, { status: 409, statusText: 'Conflict' });
    expect(pagina.guardado.conflicto()).toBe(true);
    expect(pagina.paso()).toBe(1);
  });
  it('recuerda el espacio solo después de confirmar el guardado en el servidor', () => {
    const navegar = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const pagina = TestBed.createComponent(SeleccionEspacioComponent).componentInstance;
    http.expectOne(raiz + 'perfil').flush(administrador);
    http
      .expectOne(raiz + 'espacios/resumen')
      .flush({ negocio: { saldo: 400 }, personal: { saldo: 100 } });
    pagina.recordar.set(true);
    pagina.elegir('Personal');
    const guardar = http.expectOne(raiz + 'perfil/preferencias');
    expect(guardar.request.body).toEqual({ espacioInicial: 'Personal', rowVersion: 'a1' });
    expect(navegar).not.toHaveBeenCalled();
    guardar.flush({ ...administrador.preferencias, espacioInicial: 'Personal' });
    expect(navegar).toHaveBeenCalledWith('/personal/panel', { replaceUrl: true });
  });
  it('asigna el error de confirmación del correo al control passwordActual', () => {
    const vista = TestBed.createComponent(PerfilComponent);
    const pagina = vista.componentInstance;
    http.expectOne(raiz + 'perfil').flush(administrador);
    vista.detectChanges();
    pagina.datos.patchValue({ correo: 'nuevo@example.com' });
    pagina.guardar();
    const peticion = http.expectOne(raiz + 'perfil');
    expect(peticion.request.body.rowVersion).toBe('p1');
    peticion.flush(
      { errors: { PasswordActual: ['Confirma tu contraseña.'] } },
      { status: 400, statusText: 'Bad Request' },
    );
    expect(pagina.datos.controls['passwordActual'].getError('servidor')).toBe('Confirma tu contraseña.');
  });
  it('no cambia la contraseña si la confirmación difiere', () => {
    const pagina = TestBed.createComponent(PerfilComponent).componentInstance;
    http.expectOne(raiz + 'perfil').flush(administrador);
    pagina.cambiar('seguridad');
    pagina.claves.patchValue({
      passwordActual: 'Anterior1',
      nuevaPassword: 'Nueva1234',
      confirmacion: 'Nueva5678',
    });
    pagina.guardar();
    expect(pagina.claves.controls['confirmacion'].hasError('distintas')).toBe(true);
    http.expectNone(raiz + 'perfil/password');
  });
  it('cancela el borrado local sin afectar los datos de la sesión', async () => {
    localStorage.setItem('gestion360.plegado', '1');
    vi.spyOn(TestBed.inject(ServicioModal), 'confirmar').mockResolvedValue(false);
    const pagina = TestBed.createComponent(DatosPerfilComponent).componentInstance;
    await pagina.borrar();
    expect(localStorage.getItem('gestion360.plegado')).toBe('1');
  });
  it('valida la plantilla antes de solicitar la importación', () => {
    const pagina = TestBed.createComponent(DatosPerfilComponent).componentInstance;
    pagina.seleccionar(new File(['x'], 'lista.csv'));
    expect(pagina.archivo()).toBeNull();
    expect(pagina.error()).toContain('XLSX');
    pagina.seleccionar(new File(['x'], 'lista.xlsx'));
    expect(pagina.archivo()?.name).toBe('lista.xlsx');
  });
  it('distingue los filtros de avisos y refresca la campana al marcar uno como leído', () => {
    expect(parametrosAvisos('pendientes').noLeidas).toBe(true);
    expect(parametrosAvisos('Personal').espacio).toBe('Personal');
    expect(parametrosAvisos('todas').espacio).toBeUndefined();
    const avisos = TestBed.inject(EstadoNotificaciones);
    avisos.total.set(1);
    avisos.leer('n1').subscribe();
    http
      .expectOne(raiz + 'notificaciones/n1/leer')
      .flush(null, { status: 204, statusText: 'No Content' });
    http
      .expectOne((r) => r.url === raiz + 'notificaciones' && r.params.get('noLeidas') === 'true')
      .flush({ items: [], totalItems: 0 });
    expect(avisos.pendientes()).toBe(false);
    expect(avisos.revision()).toBe(1);
  });
});
