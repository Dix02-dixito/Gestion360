import { HttpEvent, HttpEventType } from '@angular/common/http';
import { WritableSignal } from '@angular/core';
import { filter, finalize, Observable, tap } from 'rxjs';

export function comprobanteValido(archivo: File) {
  return (
    ['application/pdf', 'image/jpeg', 'image/png', 'image/webp'].includes(archivo.type) &&
    archivo.size > 0 &&
    archivo.size <= 5 * 1024 * 1024
  );
}
export const errorComprobante = 'Selecciona un PDF, JPG, PNG o WebP de hasta 5 MB.';
export function subirConProgreso<T>(
  envio: Observable<HttpEvent<T>>,
  archivo: File,
  progreso: WritableSignal<number>,
) {
  progreso.set(1);
  return envio.pipe(
    tap((e) => {
      if (e.type === HttpEventType.UploadProgress)
        progreso.set(Math.min(99, Math.round((100 * e.loaded) / (e.total || archivo.size))));
    }),
    filter((e) => e.type === HttpEventType.Response),
    finalize(() => progreso.set(0)),
  );
}
