import { inject } from '@angular/core';
import { CanActivateFn, Routes } from '@angular/router';
import { accesoProtegido, soloInvitados } from './nucleo/autenticacion/guard-autenticacion';
import { EstadoEspacio } from './nucleo/estado/estado-espacio';
import { inicio } from './nucleo/autenticacion/inicio';

const activarEspacio: CanActivateFn = (_, estado) => {
  const espacio = estado.url.split('/')[1];
  if (espacio === 'personal' || espacio === 'negocio') inject(EstadoEspacio).activar(espacio);
  return true;
};
const resumen = () => import('./paginas/resumen/resumen.component').then((m) => m.ResumenComponent);
export const rutas: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'inicio' },
  {
    path: '',
    canActivate: [soloInvitados],
    loadComponent: () =>
      import('./diseno/estructura-autenticacion/estructura-autenticacion.component').then(
        (m) => m.EstructuraAutenticacionComponent,
      ),
    children: [
      {
        path: 'iniciar-sesion',
        title: 'Iniciar sesión · Gestión360',
        loadComponent: () =>
          import('./paginas/acceso/inicio-sesion/inicio-sesion.component').then(
            (m) => m.InicioSesionComponent,
          ),
      },
      {
        path: 'recuperar-contrasena',
        title: 'Recuperar contraseña · Gestión360',
        loadComponent: () =>
          import('./paginas/acceso/recuperar-contrasena/recuperar-contrasena.component').then(
            (m) => m.RecuperarContrasenaComponent,
          ),
      },
    ],
  },
  {
    path: '',
    canActivate: [accesoProtegido],
    children: [
      { path: 'inicio', canActivate: [inicio], loadComponent: resumen },
      {
        path: 'seleccionar-espacio',
        title: 'Seleccionar espacio · Gestión360',
        loadComponent: () =>
          import('./paginas/acceso/seleccion-espacio/seleccion-espacio.component').then(
            (m) => m.SeleccionEspacioComponent,
          ),
      },
    ],
  },
  {
    path: '',
    canActivate: [accesoProtegido],
    canActivateChild: [activarEspacio],
    loadComponent: () =>
      import('./diseno/estructura-principal/estructura-principal.component').then(
        (m) => m.EstructuraPrincipalComponent,
      ),
    loadChildren: () => import('./principal.routes').then((m) => m.rutasPrincipales),
  },
  { path: '**', redirectTo: '' },
];
