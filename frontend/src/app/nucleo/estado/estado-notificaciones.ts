import { computed, DestroyRef, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NotificacionesService } from '../api/api/notificaciones.service';
import { NotificacionDto } from '../api/model/notificacionDto';
import { catchError, EMPTY, switchMap, tap } from 'rxjs';

@Injectable()
export class EstadoNotificaciones {
  private readonly api = inject(NotificacionesService);
  private readonly destruir = inject(DestroyRef);
  private solicitud = 0;
  readonly revision = signal(0);
  actualizar() {
    this.revision.update((n) => n + 1);
    this.consultar().pipe(takeUntilDestroyed(this.destruir)).subscribe();
  }
  readonly avisos = signal<NotificacionDto[]>([]);
  readonly total = signal(0);
  readonly pendientes = computed(() => this.total() > 0);
  readonly fallo = signal(false);
  consultar() {
    const actual = ++this.solicitud;
    return this.api.notificacionesListar({ page: 1, pageSize: 5, noLeidas: true, sortDir: 'desc' }).pipe(
      tap((p) => {
        if (actual !== this.solicitud) return;
        this.avisos.set(p.items);
        this.total.set(p.totalItems);
        this.fallo.set(false);
      }),
      catchError(() => {
        if (actual === this.solicitud) this.fallo.set(true);
        return EMPTY;
      }),
    );
  }
  leer(id: string) {
    return this.api.notificacionesLeer({ id }).pipe(
      tap(() => this.revision.update((n) => n + 1)),
      switchMap(() => this.consultar()),
    );
  }
}
