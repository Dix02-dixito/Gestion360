import { isDevMode } from '@angular/core';
import { Routes } from '@angular/router';
import { pantallas } from './nucleo/estado/navegacion';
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
  ...pantallas
    .filter((p) => ['/cuentas', '/cuentas/transferencias', '/indice'].includes(p.ruta))
    .map((p) => ({
      path: p.ruta.slice(1),
      title: p.nombre + ' · Gestión360',
      data: { titulo: p.nombre },
      loadComponent: () => import('./paginas/resumen/resumen.component').then((m) => m.ResumenComponent),
    })),
];
