import { Routes } from '@angular/router';
export const rutasVentas: Routes = [
  {
    path: 'negocio/punto-venta',
    title: 'Punto de venta · Gestión360',
    loadComponent: () =>
      import('./punto-venta/punto-venta.component').then((m) => m.PuntoVentaComponent),
  },
  {
    path: 'negocio/ventas',
    title: 'Historial de ventas · Gestión360',
    loadComponent: () =>
      import('./historial-ventas/historial-ventas.component').then((m) => m.HistorialVentasComponent),
  },
  {
    path: 'negocio/pedidos',
    title: 'Pedidos · Gestión360',
    loadComponent: () => import('./pedidos/pedidos.component').then((m) => m.PedidosComponent),
  },
  {
    path: 'negocio/pedidos/nuevo',
    title: 'Nuevo pedido · Gestión360',
    loadComponent: () =>
      import('./formulario-pedido/formulario-pedido.component').then((m) => m.FormularioPedidoComponent),
  },
  {
    path: 'negocio/pedidos/:id/editar',
    title: 'Editar pedido · Gestión360',
    loadComponent: () =>
      import('./formulario-pedido/formulario-pedido.component').then((m) => m.FormularioPedidoComponent),
  },
  {
    path: 'negocio/pedidos/:id',
    title: 'Detalle del pedido · Gestión360',
    loadComponent: () =>
      import('./detalle-pedido/detalle-pedido.component').then((m) => m.DetallePedidoComponent),
  },
  {
    path: 'negocio/cuentas-por-cobrar',
    title: 'Cuentas por cobrar · Gestión360',
    loadComponent: () => import('./cobros/cobros.component').then((m) => m.CobrosComponent),
  },
  {
    path: 'negocio/devoluciones',
    title: 'Devoluciones · Gestión360',
    loadComponent: () =>
      import('./devoluciones/devoluciones.component').then((m) => m.DevolucionesComponent),
  },
  {
    path: 'negocio/clientes',
    title: 'Clientes · Gestión360',
    loadComponent: () => import('./clientes/clientes.component').then((m) => m.ClientesComponent),
  },
  {
    path: 'negocio/clientes/:id',
    title: 'Cliente · Gestión360',
    loadComponent: () => import('./clientes/clientes.component').then((m) => m.ClientesComponent),
  },
];
