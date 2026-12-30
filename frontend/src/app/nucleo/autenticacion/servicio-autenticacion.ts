import { EstadoTablas } from '../estado/estado-tablas';
import { EstadoPeriodo } from '../estado/estado-periodo';
import { EstadoEspacio } from '../estado/estado-espacio';
import { HttpContext } from '@angular/common/http';
import { computed, DestroyRef, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import {
  catchError,
  defer,
  finalize,
  firstValueFrom,
  from,
  map,
  Observable,
  of,
  shareReplay,
  tap,
  throwError,
  timeout,
} from 'rxjs';
import { AuthService } from '../api/api/auth.service';
import type { Login } from '../api/model/login';
import type { SesionDto } from '../api/model/sesionDto';
import { SILENCIOSO } from './interceptor-errores';
import { ServicioNotificacionesToast } from '../servicios/servicio-notificaciones-toast';

const CLAVE = 'gestion360.sesion';
interface Registro {
  id: string;
  credenciales: SesionDto;
}
function leer(almacen: Storage): Registro | null {
  try {
    const datos: Registro | null = JSON.parse(almacen.getItem(CLAVE) ?? 'null');
    if (
      datos?.id &&
      datos.credenciales?.accessToken &&
      datos.credenciales.refreshToken &&
      Date.parse(datos.credenciales.refreshExpiraEn) > Date.now()
    )
      return datos;
  } catch {
    return null;
  }
  return null;
}

@Injectable({ providedIn: 'root' })
export class ServicioAutenticacion {
  private readonly api = inject(AuthService);
  private readonly router = inject(Router);
  private readonly avisos = inject(ServicioNotificacionesToast);
  private readonly tablas = inject(EstadoTablas);
  private readonly periodo = inject(EstadoPeriodo);
  private readonly espacio = inject(EstadoEspacio);
  private persistente = !leer(sessionStorage);
  private readonly registro = signal(leer(sessionStorage) ?? leer(localStorage));
  readonly sesion = computed(() => this.registro()?.credenciales ?? null);
  readonly id = computed(() => this.registro()?.id);
  private enCurso?: Observable<SesionDto>;
  constructor() {
    const sincronizar = (e: StorageEvent) => {
      if (e.storageArea !== localStorage || e.key !== CLAVE || !this.persistente) return;
      const vigente = leer(localStorage);
      if (vigente?.id === this.id()) this.registro.set(vigente);
      else if (this.sesion()) location.reload();
    };
    window.addEventListener('storage', sincronizar);
    inject(DestroyRef).onDestroy(() => window.removeEventListener('storage', sincronizar));
  }
  private guardar(registro: Registro) {
    const almacen = this.persistente ? localStorage : sessionStorage;
    almacen.setItem(CLAVE, JSON.stringify(registro));
    this.registro.set(registro);
  }
  iniciar(login: Login, recordar: boolean, context: HttpContext) {
    return this.api.authLogin({ login }, 'body', false, { context }).pipe(
      tap((credenciales) => {
        this.limpiarVista();
        this.persistente = recordar;
        (recordar ? sessionStorage : localStorage).removeItem(CLAVE);
        this.guardar({ id: crypto.randomUUID(), credenciales });
      }),
    );
  }
  renovar(): Observable<SesionDto> {
    if (this.enCurso) return this.enCurso;
    const anterior = this.registro();
    if (!anterior) return throwError(() => new Error('Sesión cerrada.'));
    // Otra pestaña puede haber rotado el token mientras se esperaba el bloqueo.
    const rotar = async () => {
      const vigente = this.persistente ? leer(localStorage) : this.registro();
      if (!vigente || vigente.id !== anterior.id || this.id() !== anterior.id)
        throw new Error('La sesión cambió.');
      if (vigente.credenciales.refreshToken !== anterior.credenciales.refreshToken) {
        this.registro.set(vigente);
        return vigente.credenciales;
      }
      const renovar = { refreshToken: vigente.credenciales.refreshToken };
      const context = new HttpContext().set(SILENCIOSO, true);
      const credenciales = await firstValueFrom(
        this.api.authRenovar({ renovar }, 'body', false, { context }).pipe(timeout(15000)),
      );
      if (this.id() !== anterior.id || (this.persistente && leer(localStorage)?.id !== anterior.id))
        throw new Error('La sesión cambió.');
      this.guardar({ id: anterior.id, credenciales });
      return credenciales;
    };
    this.enCurso = defer(() =>
      from(this.persistente && navigator.locks ? navigator.locks.request(CLAVE, rotar) : rotar()),
    ).pipe(
      catchError((error: unknown) => {
        this.caducar(anterior.id);
        return throwError(() => error);
      }),
      finalize(() => {
        if (this.id() === anterior.id) this.enCurso = undefined;
      }),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    return this.enCurso;
  }
  comprobar() {
    const actual = this.sesion();
    if (!actual) return of(false);
    if (Date.parse(actual.expiraEn) > Date.now() + 10000) return of(true);
    return this.renovar().pipe(
      map(() => true),
      catchError(() => of(false)),
    );
  }
  private limpiarVista() {
    this.tablas.limpiar();
    this.periodo.seleccionado.set(this.periodo.opciones[0]);
    this.espacio.restablecer();
    this.avisos.avisos.set([]);
  }
  private limpiar() {
    this.limpiarVista();
    const almacen = this.persistente ? localStorage : sessionStorage;
    if (!leer(almacen) || leer(almacen)?.id === this.id()) almacen.removeItem(CLAVE);
    this.registro.set(null);
    this.enCurso = undefined;
  }
  caducar(id: string) {
    if (this.id() !== id) return;
    this.limpiar();
    this.avisos.mostrar('Tu sesión terminó. Vuelve a iniciar sesión.', 'peligro');
    void this.router.navigateByUrl('/iniciar-sesion', { replaceUrl: true });
  }
  salir(destino: '/iniciar-sesion' | '/recuperar-contrasena' = '/iniciar-sesion') {
    const refreshToken = this.sesion()?.refreshToken;
    this.limpiar();
    void this.router.navigateByUrl(destino, { replaceUrl: true });
    if (refreshToken)
      this.api
        .authSalir({ salir: { refreshToken } })
        .pipe(
          timeout(10000),
          catchError(() => of(undefined)),
        )
        .subscribe();
  }
  solicitar(correo: string, context: HttpContext) {
    return this.api.authSolicitarCodigo({ solicitarCodigo: { correo } }, 'body', false, { context });
  }
  verificar(correo: string, codigo: string, context: HttpContext) {
    return this.api.authVerificarCodigo({ verificarCodigo: { correo, codigo } }, 'body', false, {
      context,
    });
  }
  restablecer(
    correo: string,
    tokenRestablecimiento: string,
    nuevaPassword: string,
    context: HttpContext,
  ) {
    return this.api.authRestablecerPassword(
      { restablecerPassword: { correo, tokenRestablecimiento, nuevaPassword } },
      'body',
      false,
      { context },
    );
  }
}
