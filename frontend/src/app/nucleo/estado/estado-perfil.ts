import { Injectable, inject, signal, computed, Signal, DestroyRef } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { switchMap, catchError, of, Observable, startWith, distinctUntilChanged } from 'rxjs';
import { PerfilService } from '../api/api/perfil.service';
import { ArchivosService } from '../api/api/archivos.service';
import { PerfilDto } from '../api/model/perfilDto';
import { iniciales } from '../utilidades/formatos';

export function imagenPrivada(id: Signal<string | null | undefined>) {
  const api = inject(ArchivosService);
  return toSignal(
    toObservable(id).pipe(
      distinctUntilChanged(),
      switchMap((valor) =>
        !valor
          ? of('')
          : api.archivosDescargar({ id: valor }).pipe(
              switchMap(
                (blob) =>
                  new Observable<string>((suscriptor) => {
                    const url = URL.createObjectURL(blob);
                    suscriptor.next(url);
                    return () => URL.revokeObjectURL(url);
                  }),
              ),
              startWith(''),
              catchError(() => of('')),
            ),
      ),
    ),
    { initialValue: '' },
  );
}

@Injectable()
export class EstadoPerfil {
  private readonly api = inject(PerfilService);
  private readonly destruir = inject(DestroyRef);
  readonly datos = signal<PerfilDto | null>(null);
  readonly fallo = signal(false);
  readonly cargando = signal(false);
  readonly letras = computed(() => iniciales(this.datos()?.nombre || 'Administrador'));
  readonly foto = imagenPrivada(computed(() => this.datos()?.avatarId));
  constructor() {
    this.recargar();
  }
  recargar() {
    if (this.cargando()) return;
    this.cargando.set(true);
    this.fallo.set(false);
    this.api
      .perfilObtener()
      .pipe(takeUntilDestroyed(this.destruir))
      .subscribe({
        next: (perfil) => {
          this.cargando.set(false);
          this.datos.set(perfil);
        },
        error: () => {
          this.cargando.set(false);
          this.fallo.set(true);
        },
      });
  }
}
