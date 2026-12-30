import { computed, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import {
  catchError,
  defer,
  EMPTY,
  expand,
  map,
  Observable,
  of,
  reduce,
  startWith,
  switchMap,
} from 'rxjs';
import { PaginaResultado } from '@app/compartido/modelos/pagina-resultado';

export function consultaReactiva<P, T>(parametros: () => P, consultar: (p: P) => Observable<T>) {
  const version = signal(0);
  const origen = computed(() => ({ parametros: parametros(), version: version() }));
  const estado = toSignal(
    toObservable(origen).pipe(
      switchMap(({ parametros }) =>
        defer(() => consultar(parametros)).pipe(
          map((datos) => ({ datos, fallo: false })),
          startWith({ datos: null, fallo: false }),
          catchError(() => of({ datos: null, fallo: true })),
        ),
      ),
    ),
    { initialValue: { datos: null, fallo: false } },
  );
  return {
    datos: computed(() => estado().datos),
    fallo: computed(() => estado().fallo),
    recargar: () => version.update((v) => v + 1),
  };
}

export function todasLasPaginas<T>(leer: (pagina: number) => Observable<PaginaResultado<T>>) {
  return leer(1).pipe(
    expand((p) => (p.page < p.totalPages ? leer(p.page + 1) : EMPTY)),
    reduce((lista, p) => {
      lista.push(...p.items);
      return lista;
    }, new Array<T>()),
  );
}
