import { inject, isDevMode } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { forkJoin, map, catchError, of } from 'rxjs';
import { PerfilService } from '../api/api/perfil.service';
import { NegocioService } from '../api/api/negocio.service';
import { Espacio } from '../api/model/espacio';

export function destinoInicial(
  completo: boolean,
  espacio: Espacio | null | undefined,
  volver: string | null,
) {
  if (!completo && (espacio !== 'Personal' || volver?.startsWith('/negocio/')))
    return '/configuracion-inicial';
  if (
    volver &&
    !volver.includes('\\') &&
    ((isDevMode() && volver === '/componentes') ||
      /^\/(negocio|personal|cuentas|perfil|configuracion-inicial|notificaciones|indice|seleccionar-espacio)(?:\/|\?|$)/.test(
        volver,
      ))
  )
    return volver;
  return espacio
    ? espacio === 'Personal'
      ? '/personal/panel'
      : '/negocio/panel'
    : '/seleccionar-espacio';
}
export const inicio: CanActivateFn = (ruta) => {
  const router = inject(Router);
  const volver = ruta.queryParamMap.get('volver');
  return forkJoin({
    avance: inject(NegocioService).negocioAvance(),
    perfil: inject(PerfilService).perfilObtener(),
  }).pipe(
    map(({ avance, perfil }) =>
      router.parseUrl(destinoInicial(avance.completo, perfil.preferencias.espacioInicial, volver)),
    ),
    catchError(() => of(router.parseUrl('/seleccionar-espacio'))),
  );
};
