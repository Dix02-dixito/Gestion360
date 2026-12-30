import { isDevMode } from '@angular/core';
import { Routes } from '@angular/router';
import { rutasPersonales } from './paginas/dia-a-dia/dia-a-dia.routes';
import { rutasFinanzas } from './paginas/finanzas/finanzas.routes';
import { rutasCompras } from './paginas/compras/compras.routes';
import { rutasProduccion } from './paginas/produccion/produccion.routes';
import { rutasVentas } from './paginas/ventas/ventas.routes';
import { rutasInventario } from './paginas/inventario/inventario.routes';

export const rutasPrincipales: Routes = [
  ...(isDevMode()
    ? [
        {
          path: 'componentes',
          title: 'Componentes · Gestión360',
          loadComponent: () =>
            import('./paginas/componentes/componentes.component').then((m) => m.ComponentesComponent),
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
  ...rutasPersonales,
  {
    path: 'cuentas',
    title: 'Cuentas y saldos · Gestión360',
    loadComponent: () =>
      import('./paginas/cuentas/cuentas-saldos/cuentas-saldos.component').then(
        (m) => m.CuentasSaldosComponent,
      ),
  },
  {
    path: 'cuentas/transferencias',
    title: 'Transferencias · Gestión360',
    loadComponent: () =>
      import('./paginas/cuentas/transferencias/transferencias.component').then(
        (m) => m.TransferenciasComponent,
      ),
  },
  {
    path: 'indice',
    title: 'Índice de vistas · Gestión360',
    loadComponent: () =>
      import('./paginas/indice-vistas/indice-vistas.component').then((m) => m.IndiceVistasComponent),
  },
];
