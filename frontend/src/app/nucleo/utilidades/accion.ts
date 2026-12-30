import { DestroyRef, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, finalize } from 'rxjs';
import { mensajeError } from '../autenticacion/interceptor-errores';
import { ServicioNotificacionesToast } from '../servicios/servicio-notificaciones-toast';

export class Accion {
  private readonly destruir = inject(DestroyRef);
  private readonly avisos = inject(ServicioNotificacionesToast);
  readonly ocupada = signal(false);
  readonly error = signal('');
  readonly conflicto = signal(false);
  limpiar() {
    this.error.set('');
    this.conflicto.set(false);
  }
  ejecutar<T>(peticion: Observable<T>, alCompletar: (resultado: T) => void, mensaje?: string) {
    if (this.ocupada()) return;
    this.limpiar();
    this.ocupada.set(true);
    peticion
      .pipe(
        takeUntilDestroyed(this.destruir),
        finalize(() => this.ocupada.set(false)),
      )
      .subscribe({
        next: (resultado) => {
          alCompletar(resultado);
          if (mensaje) this.avisos.mostrar(mensaje);
        },
        error: (e: unknown) => {
          this.conflicto.set(e instanceof HttpErrorResponse && e.status === 409);
          this.error.set(mensajeError(e));
        },
      });
  }
}
