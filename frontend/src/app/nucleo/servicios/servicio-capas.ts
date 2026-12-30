import { configuracionIconos } from '@app/nucleo/utilidades/iconos';
import { Injectable, inject, Injector, InjectionToken, Type, signal } from '@angular/core';
import { Overlay } from '@angular/cdk/overlay';
import { ComponentPortal } from '@angular/cdk/portal';
import { NavigationStart, Router } from '@angular/router';
import { filter, merge, take, Subscription } from 'rxjs';

export class Capa<D, R> {
  readonly ocupada = signal(false);
  constructor(
    readonly datos: D,
    private readonly resolver: (valor: R | undefined) => void,
  ) {}
  cerrar(valor?: R) {
    this.resolver(valor);
  }
  cancelar() {
    if (!this.ocupada()) this.cerrar();
  }
}
const CAPA = new InjectionToken<Capa<unknown, unknown>>('Ventana de Gestión360');
export function inyectarCapa<D, R>() {
  return inject(CAPA) as Capa<D, R>;
}
export interface ContenidoCapa<D, R> {
  readonly capa: Capa<D, R>;
}

@Injectable({ providedIn: 'root' })
export class ServicioCapas {
  private readonly overlay = inject(Overlay);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  abrir<D, R>(
    componente: Type<ContenidoCapa<D, R>>,
    datos: D,
    lateral: boolean,
  ): Promise<R | undefined> {
    const posicion = this.overlay.position().global().centerVertically();
    const referencia = this.overlay.create({
      hasBackdrop: true,
      backdropClass: 'fondo-modal',
      positionStrategy: lateral ? posicion.right('0') : posicion.centerHorizontally(),
      scrollStrategy: this.overlay.scrollStrategies.block(),
      disposeOnNavigation: true,
    });
    const eventos = new Subscription();
    return new Promise<R | undefined>((resolve, reject) => {
      let finalizado = false;
      const capa = new Capa<D, R>(datos, (valor) => {
        if (finalizado) return;
        finalizado = true;
        eventos.unsubscribe();
        referencia.dispose();
        resolve(valor);
      });
      eventos.add(
        merge(
          referencia.backdropClick(),
          referencia.keydownEvents().pipe(filter((e) => e.key === 'Escape')),
        ).subscribe(() => capa.cancelar()),
      );
      eventos.add(
        merge(
          referencia.detachments(),
          this.router.events.pipe(filter((e) => e instanceof NavigationStart)),
        )
          .pipe(take(1))
          .subscribe(() => capa.cerrar()),
      );
      const injector = Injector.create({
        parent: this.injector,
        providers: [configuracionIconos, { provide: CAPA, useValue: capa }],
      });
      try {
        referencia.attach(new ComponentPortal(componente, null, injector));
      } catch (error) {
        eventos.unsubscribe();
        referencia.dispose();
        reject(error);
      }
    });
  }
}
