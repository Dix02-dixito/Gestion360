import { EstadoTablas } from '../estado/estado-tablas';
import { EstadoPeriodo } from '../estado/estado-periodo';
import { EstadoEspacio } from '../estado/estado-espacio';
import {
  HttpClient,
  HttpContext,
  HttpErrorResponse,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FormControl, FormGroup, FormArray } from '@angular/forms';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { vi } from 'vitest';
import { origenApi } from '@entornos/environment';
import { provideApi } from '../api/provide-api';
import { SesionDto } from '../api/model/sesionDto';
import { ServicioAutenticacion } from './servicio-autenticacion';
import { interceptorJwt } from './interceptor-jwt';
import { contextoFormulario, interceptorErrores, mensajeError } from './interceptor-errores';
import { ServicioNotificacionesToast } from '../servicios/servicio-notificaciones-toast';

const raiz = origenApi + '/api/v1';
const noAutorizado = { status: 401, statusText: 'Unauthorized' };
function credenciales(token: string): SesionDto {
  return {
    accessToken: token,
    refreshToken: 'refresh-' + token,
    expiraEn: new Date(Date.now() + 900000).toISOString(),
    refreshExpiraEn: new Date(Date.now() + 604800000).toISOString(),
  };
}
describe('Autenticación de Gestión360', () => {
  let http: HttpClient;
  let peticiones: HttpTestingController;
  let acceso: ServicioAutenticacion;
  const navegar = vi.fn();
  function iniciar(recordar = false) {
    acceso
      .iniciar({ correo: 'demo@example.com', password: 'prueba' }, recordar, new HttpContext())
      .subscribe();
    const inicio = peticiones.expectOne(raiz + '/auth/login');
    expect(inicio.request.headers.has('Authorization')).toBe(false);
    inicio.flush(credenciales('uno'));
  }
  beforeEach(() => {
    localStorage.clear();
    sessionStorage.clear();
    navegar.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([interceptorErrores, interceptorJwt])),
        provideHttpClientTesting(),
        provideApi({ basePath: origenApi }),
        { provide: Router, useValue: { navigateByUrl: navegar } },
      ],
    });
    http = TestBed.inject(HttpClient);
    peticiones = TestBed.inject(HttpTestingController);
    acceso = TestBed.inject(ServicioAutenticacion);
  });
  afterEach(() => {
    peticiones.verify();
    localStorage.clear();
    sessionStorage.clear();
  });
  it('solo guarda en localStorage al marcar Recordarme', () => {
    iniciar();
    expect(sessionStorage.length).toBe(1);
    expect(localStorage.length).toBe(0);
    iniciar(true);
    expect(sessionStorage.length).toBe(0);
    expect(localStorage.length).toBe(1);
  });
  it('descarta filtros, periodo y avisos del titular anterior al caducar en un equipo compartido', () => {
    iniciar();
    const tablas = TestBed.inject(EstadoTablas);
    const periodo = TestBed.inject(EstadoPeriodo);
    const espacio = TestBed.inject(EstadoEspacio);
    const avisos = TestBed.inject(ServicioNotificacionesToast);
    tablas.guardar('cuentas', { search: 'Cuenta de Ana', page: 2, pageSize: 12, filtros: {} });
    periodo.seleccionado.set(periodo.opciones[2]);
    espacio.activar('personal');
    avisos.mostrar('Saldo de Ana');
    acceso.caducar(acceso.id()!);
    expect(tablas.obtener('cuentas')).toBeUndefined();
    expect(periodo.seleccionado()).toBe(periodo.opciones[0]);
    expect(espacio.actual()).toBe('negocio');
    expect(avisos.avisos().map((a) => a.mensaje)).toEqual([
      'Tu sesión terminó. Vuelve a iniciar sesión.',
    ]);
    iniciar();
    expect(avisos.avisos()).toEqual([]);
  });
  it('excluye otras rutas y orígenes del envío del JWT', () => {
    iniciar();
    for (const url of [
      'https://externo.example/api/v1/prueba',
      origenApi + '/api/v10/test',
      raiz + '/auth/forgot-password',
    ]) {
      http.get(url).subscribe();
      const r = peticiones.expectOne(url);
      expect(r.request.headers.has('Authorization')).toBe(false);
      r.flush({});
    }
  });
  it('comparte un refresh ante varios 401 y reconoce respuestas antiguas', async () => {
    iniciar();
    const pendientes = ['ventas', 'compras', 'perfil'].map((r) =>
      firstValueFrom(http.get(raiz + '/' + r)),
    );
    const [a, b, c] = peticiones.match(() => true);
    expect(a.request.headers.get('Authorization')).toBe('Bearer uno');
    a.flush({}, noAutorizado);
    b.flush({}, noAutorizado);
    const renovar = peticiones.expectOne(raiz + '/auth/refresh');
    expect(renovar.request.headers.has('Authorization')).toBe(false);
    expect(renovar.request.body).toEqual({ refreshToken: 'refresh-uno' });
    renovar.flush(credenciales('dos'));
    await vi.waitFor(() => expect(acceso.sesion()?.accessToken).toBe('dos'));
    c.flush({}, noAutorizado);
    const reintentos = peticiones.match(() => true);
    expect(reintentos).toHaveLength(3);
    for (const r of reintentos) {
      expect(r.request.headers.get('Authorization')).toBe('Bearer dos');
      r.flush({});
    }
    await Promise.all(pendientes);
    expect(acceso.sesion()?.refreshToken).toBe('refresh-dos');
  });
  it('cierra sesión si el servidor rechaza el refresh', async () => {
    iniciar();
    const resultado = firstValueFrom(http.get(raiz + '/perfil'));
    peticiones.expectOne(raiz + '/perfil').flush({}, noAutorizado);
    peticiones.expectOne(raiz + '/auth/refresh').flush({}, noAutorizado);
    await expect(resultado).rejects.toMatchObject({ status: 401 });
    expect(acceso.sesion()).toBeNull();
    expect(navegar).toHaveBeenCalledWith('/iniciar-sesion', { replaceUrl: true });
  });
  it('no restaura una sesión cerrada mientras se renueva', async () => {
    iniciar();
    const resultado = firstValueFrom(acceso.renovar());
    const renovar = peticiones.expectOne(raiz + '/auth/refresh');
    acceso.salir();
    const cerrar = peticiones.expectOne(raiz + '/auth/logout');
    expect(cerrar.request.body).toEqual({ refreshToken: 'refresh-uno' });
    cerrar.flush(null);
    renovar.flush(credenciales('dos'));
    await expect(resultado).rejects.toThrow();
    expect(acceso.sesion()).toBeNull();
  });
  it('asigna errores de ProblemDetails en controles de una lista y muestra el aviso', async () => {
    const cantidad = new FormControl(1);
    const formulario = new FormGroup({ items: new FormArray([new FormGroup({ cantidad })]) });
    const respuesta = firstValueFrom(
      http.post(raiz + '/ventas', {}, { context: contextoFormulario(formulario) }),
    );
    peticiones
      .expectOne(raiz + '/ventas')
      .flush(
        { title: 'Revisa los campos.', errors: { 'Items[0].Cantidad': ['Sin stock.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await expect(respuesta).rejects.toMatchObject({ status: 400 });
    expect(cantidad.getError('servidor')).toBe('Sin stock.');
    expect(cantidad.touched).toBe(true);
    expect(TestBed.inject(ServicioNotificacionesToast).avisos()[0].mensaje).toBe('Revisa los campos.');
  });
  it('muestra los intentos restantes sin enviar un refresh por credenciales erróneas', async () => {
    const respuesta = firstValueFrom(
      acceso.iniciar({ correo: 'prueba@example.com', password: 'incorrecta' }, false, new HttpContext()),
    ).catch((e: HttpErrorResponse) => mensajeError(e));
    peticiones
      .expectOne(raiz + '/auth/login')
      .flush({ detail: 'Credenciales incorrectas.', intentosRestantes: 4 }, noAutorizado);
    await expect(respuesta).resolves.toContain('Intentos restantes: 4');
    expect(acceso.sesion()).toBeNull();
  });
});
