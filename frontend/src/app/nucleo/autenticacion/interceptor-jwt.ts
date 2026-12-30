import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, of, switchMap, throwError } from 'rxjs';
import { origenApi, rutaApi } from '@entornos/environment';
import { ServicioAutenticacion } from './servicio-autenticacion';

export const interceptorJwt: HttpInterceptorFn = (peticion, siguiente) => {
  const url = new URL(peticion.url, document.baseURI);
  if (
    url.origin !== origenApi ||
    !url.pathname.startsWith(rutaApi + '/') ||
    url.pathname.startsWith(rutaApi + '/auth/')
  )
    return siguiente(peticion);
  const acceso = inject(ServicioAutenticacion);
  const sesion = acceso.sesion();
  const id = acceso.id();
  if (!sesion || !id) return siguiente(peticion);
  const enviar = (token: string) =>
    siguiente(peticion.clone({ setHeaders: { Authorization: 'Bearer ' + token } }));
  return enviar(sesion.accessToken).pipe(
    catchError((error: unknown) => {
      const vigente = acceso.sesion();
      if (
        !(error instanceof HttpErrorResponse) ||
        error.status !== 401 ||
        !vigente ||
        id !== acceso.id()
      )
        return throwError(() => error);
      // Un 401 tardío de la tanda anterior reutiliza las credenciales ya renovadas.
      const actual = vigente.accessToken === sesion.accessToken ? acceso.renovar() : of(vigente);
      return actual.pipe(
        switchMap((nueva) =>
          enviar(nueva.accessToken).pipe(
            catchError((fallo: unknown) => {
              if (fallo instanceof HttpErrorResponse && fallo.status === 401) acceso.caducar(id);
              return throwError(() => fallo);
            }),
          ),
        ),
      );
    }),
  );
};
