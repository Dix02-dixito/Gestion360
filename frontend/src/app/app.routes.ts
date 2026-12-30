import { rutasFinanzas } from './paginas/finanzas/finanzas.routes';
import { rutasCompras } from './paginas/compras/compras.routes';
import { rutasProduccion } from './paginas/produccion/produccion.routes';
import { rutasVentas } from './paginas/ventas/ventas.routes';
import { rutasInventario } from './paginas/inventario/inventario.routes';
import { inject, isDevMode } from '@angular/core';
import { CanActivateFn, Routes } from '@angular/router';
import { accesoProtegido, soloInvitados } from './nucleo/autenticacion/guard-autenticacion';
import { EstadoEspacio } from './nucleo/estado/estado-espacio';
import { inicio } from './nucleo/autenticacion/inicio';
import { pantallas } from './nucleo/estado/navegacion';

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
    children: [
      ...(isDevMode()
        ? [
            {
              path: 'componentes',
              title: 'Componentes · Gestión360',
              loadComponent: () =>
                import('./paginas/componentes/componentes.component').then(
                  (m) => m.ComponentesComponent,
                ),
            },
          ]
        : []),
      {
        path: 'perfil',
        title: 'Mi perfil · Gestión360',
        loadComponent: () =>
          import('./paginas/acceso/perfil/perfil.component').then((m) => m.PerfilComponent),
      },
      {
        path: 'notificaciones',
        title: 'Notificaciones · Gestión360',
        loadComponent: () =>
          import('./paginas/acceso/notificaciones/notificaciones.component').then(
            (m) => m.NotificacionesComponent,
          ),
      },
      {
        path: 'configuracion-inicial',
        title: 'Configuración del negocio · Gestión360',
        loadComponent: () =>
          import('./paginas/acceso/configuracion-inicial/configuracion-inicial.component').then(
            (m) => m.ConfiguracionInicialComponent,
          ),
      },
      ...rutasInventario,
      ...rutasVentas,
      ...rutasCompras,
      ...rutasProduccion,
      ...rutasFinanzas,
      ...pantallas
        .filter(
          (p) =>
            ![
              ...rutasInventario,
              ...rutasVentas,
              ...rutasCompras,
              ...rutasProduccion,
              ...rutasFinanzas,
            ].some((r) => '/' + r.path === p.ruta),
        )
        .filter(
          (p) =>
            !['/seleccionar-espacio', '/perfil', '/configuracion-inicial', '/notificaciones'].includes(
              p.ruta,
            ),
        )
        .map((p) => ({
          path: p.ruta.slice(1),
          title: p.nombre + ' · Gestión360',
          data: { titulo: p.nombre },
          loadComponent: resumen,
        })),
    ],
  },
  { path: '**', redirectTo: '' },
];
