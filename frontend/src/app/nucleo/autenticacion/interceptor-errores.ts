import {
  HttpContext,
  HttpContextToken,
  HttpErrorResponse,
  HttpInterceptorFn,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { AbstractControl } from '@angular/forms';
import { catchError, from, mergeMap, of, throwError } from 'rxjs';
import { ServicioNotificacionesToast } from '../servicios/servicio-notificaciones-toast';
import type { ValidationProblemDetails } from '../api/model/validationProblemDetails';

export const FORMULARIO = new HttpContextToken<AbstractControl | null>(() => null);
export const SILENCIOSO = new HttpContextToken(() => false);
export const contextoFormulario = (formulario: AbstractControl) =>
  new HttpContext().set(FORMULARIO, formulario);

export function marcarErrores(formulario: AbstractControl, errores: ValidationProblemDetails['errors']) {
  for (const [campo, mensajes] of Object.entries(errores)) {
    const ruta = campo
      .replace(/^\$\.?/, '')
      .replace(/\[(\d+)\]/g, '.$1')
      .split('.')
      .map((p) => p.charAt(0).toLowerCase() + p.slice(1));
    const control = formulario.get(ruta);
    if (control && Array.isArray(mensajes) && mensajes.length) {
      control.setErrors({ ...control.errors, servidor: mensajes[0] });
      control.markAsTouched();
    }
  }
}
export function mensajeError(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) return 'Ocurrió un error inesperado.';
  if (error.status === 0 || error.status === 502 || error.status === 504)
    return 'No se pudo conectar con el servidor. Vuelve a intentarlo.';
  const datos: Partial<ValidationProblemDetails> = error.error ?? {};
  const intentos = datos['intentosRestantes'];
  const texto = datos.detail || datos.title || 'No se pudo completar la solicitud.';
  return typeof intentos === 'number' && intentos > 0
    ? texto + ' Intentos restantes: ' + intentos + '.'
    : texto;
}
export const interceptorErrores: HttpInterceptorFn = (peticion, siguiente) => {
  const toast = inject(ServicioNotificacionesToast);
  return siguiente(peticion).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse)) return throwError(() => error);
      const contenido =
        error.error instanceof Blob && error.error.type.includes('json')
          ? from(
              error.error
                .text()
                .then((texto: string) => JSON.parse(texto) as unknown)
                .catch(() => null),
            )
          : of<unknown>(error.error);
      return contenido.pipe(
        mergeMap((datos) => {
          const problema = datos as Partial<ValidationProblemDetails> | null;
          const formulario = peticion.context.get(FORMULARIO);
          if (error.status === 400 && formulario && problema?.errors)
            marcarErrores(formulario, problema.errors);
          const respuesta =
            error.error === datos
              ? error
              : new HttpErrorResponse({ ...error, error: datos, url: error.url ?? undefined });
          if (
            !peticion.context.get(SILENCIOSO) &&
            !(error.status === 401 && !peticion.url.endsWith('/auth/login'))
          )
            toast.mostrar(mensajeError(respuesta), 'peligro');
          return throwError(() => respuesta);
        }),
      );
    }),
  );
};
