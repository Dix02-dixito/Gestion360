import { Routes } from '@angular/router';
export const rutasCompras: Routes = [
  {
    path: 'negocio/compras',
    title: 'Historial de compras · Gestión360',
    loadComponent: () =>
      import('./historial-compras/historial-compras.component').then((m) => m.HistorialComprasComponent),
  },
  {
    path: 'negocio/compras/nueva',
    title: 'Registrar compra · Gestión360',
    loadComponent: () =>
      import('./formulario-compra/formulario-compra.component').then((m) => m.FormularioCompraComponent),
  },
  {
    path: 'negocio/proveedores',
    title: 'Proveedores · Gestión360',
    loadComponent: () =>
      import('./proveedores/proveedores.component').then((m) => m.ProveedoresComponent),
  },
  {
    path: 'negocio/cuentas-por-pagar',
    title: 'Cuentas por pagar · Gestión360',
    loadComponent: () =>
      import('./cuentas-por-pagar/cuentas-por-pagar.component').then((m) => m.CuentasPorPagarComponent),
  },
];
