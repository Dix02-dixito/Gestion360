import { inject, Injectable, InjectionToken } from '@angular/core';
import {
  HttpClient, HttpErrorResponse, HttpEventType, HttpInterceptorFn,
  provideHttpClient, withInterceptors
} from '@angular/common/http';
import { FormGroup } from '@angular/forms';
import { catchError, finalize, map, Observable, of, shareReplay, switchMap, tap, throwError } from 'rxjs';

export const ORIGEN_API = new InjectionToken<string>('Origen de Gestión360');

interface Sesion {
  accessToken: string;
  refreshToken: string;
  expiraEn: string;
  refreshExpiraEn: string;
}

@Injectable({ providedIn: 'root' })
export class Sesiones {
  private http = inject(HttpClient);
  private auth = inject(ORIGEN_API) + '/api/v1/auth';
  private actual?: Sesion;
  private renovacion?: Observable<Sesion>;
  private generacion = 0;
  get version() { return this.generacion; }

  get token() { return this.actual?.accessToken; }

  entrar(correo: string, password: string) {
    return this.http.post<Sesion>(this.auth + '/login', { correo, password }).pipe(
      tap(s => { this.generacion++; this.actual = s; this.renovacion = undefined; })
    );
  }

  salir() {
    this.generacion++;
    const refreshToken = this.actual?.refreshToken;
    this.actual = undefined;
    this.renovacion = undefined;
    return refreshToken ? this.http.post<void>(this.auth + '/logout', { refreshToken }) : of(undefined);
  }

  renovar(fallido: string): Observable<Sesion> {
    const previa = this.actual;
    if (!previa) return throwError(() => new Error('Inicia sesión.'));
    if (previa.accessToken !== fallido) return of(previa);
    if (!this.renovacion) {
      const pendiente = this.http.post<Sesion>(this.auth + '/refresh', {
        refreshToken: previa.refreshToken
      }).pipe(
        map(nueva => {
          if (this.actual !== previa) throw new Error('La sesión cambió.');
          this.actual = nueva;
          return nueva;
        }),
        catchError(error => {
          if (this.actual === previa) this.actual = undefined;
          return throwError(() => error);
        }),
        finalize(() => { if (this.renovacion === pendiente) this.renovacion = undefined; }),
        shareReplay({ bufferSize: 1, refCount: false })
      );
      this.renovacion = pendiente;
    }
    return this.renovacion;
  }
}

export const jwt: HttpInterceptorFn = (req, next) => {
  const origen = inject(ORIGEN_API);
  const url = new URL(req.url, document.baseURI);
  if (url.origin !== origen || !url.pathname.startsWith('/api/v1/') || url.pathname.startsWith('/api/v1/auth/'))
    return next(req);
  const sesiones = inject(Sesiones);
  const version = sesiones.version;
  const anterior = sesiones.token;
  if (!anterior) return next(req);
  const enviar = (token: string) => next(req.clone({ setHeaders: { Authorization: 'Bearer ' + token } }));
  return enviar(anterior).pipe(catchError((error: HttpErrorResponse) =>
    error.status === 401 && sesiones.version === version
      ? sesiones.renovar(anterior).pipe(switchMap(s => enviar(s.accessToken)))
      : throwError(() => error)
  ));
};

export const proveedoresGestion360 = [
  { provide: ORIGEN_API, useValue: 'http://127.0.0.1:5260' },
  provideHttpClient(withInterceptors([jwt]))
];

export async function marcarErrores(error: HttpErrorResponse, formulario: FormGroup): Promise<string> {
  let problema = error.error;
  if (problema instanceof Blob) {
    try { problema = JSON.parse(await problema.text()); }
    catch { return 'No se pudo descargar el archivo.'; }
  }
  if (error.status === 400) {
    for (const [campo, mensajes] of Object.entries(problema?.errors ?? {})) {
      const control = formulario.get(campo.replace(/\[(\d+)\]/g, '.$1'));
      control?.setErrors({ ...control.errors, servidor: mensajes });
      control?.markAsTouched();
    }
  }
  return problema?.detail ?? problema?.title ?? 'No se pudo completar la operación.';
}

export interface Pagina<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
}
interface Producto { id: string; nombre: string; stock: number; precio: number; rowVersion: string; }

@Injectable({ providedIn: 'root' })
export class Catalogo {
  private http = inject(HttpClient);
  private base = inject(ORIGEN_API) + '/api/v1/productos';

  listar(page = 1, search = '') {
    const params = { page, pageSize: 10, search, sortBy: 'nombre', sortDir: 'asc' };
    return this.http.get<Pagina<Producto>>(this.base, { params });
  }

  subir(id: string, archivo: File) {
    const datos = new FormData();
    datos.append('archivo', archivo);
    return this.http.post(this.base + '/' + encodeURIComponent(id) + '/imagenes', datos, {
      observe: 'events', reportProgress: true
    }).pipe(map(evento => {
      if (evento.type === HttpEventType.Response) return 100;
      if (evento.type === HttpEventType.UploadProgress && evento.total)
        return Math.min(99, Math.round(100 * evento.loaded / evento.total));
      return null;
    }));
  }

  descargar(search = '') {
    return this.http.get(this.base + '/exportar', {
      params: { formato: 'xlsx', search, sortBy: 'nombre', sortDir: 'asc' },
      observe: 'response', responseType: 'blob'
    }).pipe(tap(respuesta => {
      if (!respuesta.body) return;
      const cabecera = respuesta.headers.get('Content-Disposition') ?? '';
      const nombre = /filename\*=UTF-8''([^;]+)/i.exec(cabecera)?.[1];
      const enlace = document.createElement('a');
      enlace.href = URL.createObjectURL(respuesta.body);
      enlace.download = nombre ? decodeURIComponent(nombre) : 'Productos.xlsx';
      enlace.click();
      setTimeout(() => URL.revokeObjectURL(enlace.href), 1000);
    }));
  }
}
