import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';

import { ServicioAutenticacion } from './servicio-autenticacion';

export const accesoProtegido: CanActivateFn = (_, estado) => {
  const router = inject(Router);
  return inject(ServicioAutenticacion)
    .comprobar()
    .pipe(
      map(
        (valida) =>
          valida || router.createUrlTree(['/iniciar-sesion'], { queryParams: { volver: estado.url } }),
      ),
    );
};
export const soloInvitados: CanActivateFn = () => {
  const router = inject(Router);

  return inject(ServicioAutenticacion)
    .comprobar()
    .pipe(map((valida) => (valida ? router.parseUrl('/inicio') : true)));
};
