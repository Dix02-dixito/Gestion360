import { Routes } from '@angular/router';
export const rutasFinanzas: Routes = [
  {
    path: 'negocio/caja',
    title: 'Caja · Gestión360',
    loadComponent: () => import('./caja/caja.component').then((m) => m.CajaComponent),
  },
  {
    path: 'negocio/finanzas',
    title: 'Ingresos y egresos · Gestión360',
    loadComponent: () =>
      import('./ingresos-egresos/ingresos-egresos.component').then((m) => m.IngresosEgresosComponent),
  },
  {
    path: 'negocio/categorias-financieras',
    title: 'Categorías financieras · Gestión360',
    loadComponent: () =>
      import('./categorias-financieras/categorias-financieras.component').then(
        (m) => m.CategoriasFinancierasComponent,
      ),
  },
  {
    path: 'negocio/reportes',
    title: 'Reportes financieros · Gestión360',
    loadComponent: () =>
      import('./reportes-financieros/reportes-financieros.component').then(
        (m) => m.ReportesFinancierosComponent,
      ),
  },
  {
    path: 'negocio/rendimiento',
    title: 'Rendimiento de productos · Gestión360',
    loadComponent: () =>
      import('./rendimiento-productos/rendimiento-productos.component').then(
        (m) => m.RendimientoProductosComponent,
      ),
  },
];
