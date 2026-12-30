import { Routes } from '@angular/router';
export const rutasInventario: Routes = [
  {
    path: 'negocio/panel',
    title: 'Dashboard · Gestión360',
    loadComponent: () =>
      import('./panel-negocio/panel-negocio.component').then((m) => m.PanelNegocioComponent),
  },
  {
    path: 'negocio/productos',
    title: 'Productos · Gestión360',
    loadComponent: () =>
      import('./listado-productos/listado-productos.component').then((m) => m.ListadoProductosComponent),
  },
  {
    path: 'negocio/productos/nuevo',
    title: 'Nuevo producto · Gestión360',
    loadComponent: () =>
      import('./formulario-producto/formulario-producto.component').then(
        (m) => m.FormularioProductoComponent,
      ),
  },
  {
    path: 'negocio/productos/:id/editar',
    title: 'Editar producto · Gestión360',
    loadComponent: () =>
      import('./formulario-producto/formulario-producto.component').then(
        (m) => m.FormularioProductoComponent,
      ),
  },
  {
    path: 'negocio/productos/:id',
    title: 'Detalle del producto · Gestión360',
    loadComponent: () =>
      import('./detalle-producto/detalle-producto.component').then((m) => m.DetalleProductoComponent),
  },
  {
    path: 'negocio/categorias',
    title: 'Categorías · Gestión360',
    loadComponent: () =>
      import('./categorias-productos/categorias-productos.component').then(
        (m) => m.CategoriasProductosComponent,
      ),
  },
  {
    path: 'negocio/existencias',
    title: 'Existencias · Gestión360',
    loadComponent: () =>
      import('./existencias/existencias.component').then((m) => m.ExistenciasComponent),
  },
  {
    path: 'negocio/movimientos',
    title: 'Movimientos · Gestión360',
    loadComponent: () =>
      import('./movimientos-inventario/movimientos-inventario.component').then(
        (m) => m.MovimientosInventarioComponent,
      ),
  },
  {
    path: 'negocio/ajustes',
    title: 'Ajustes · Gestión360',
    loadComponent: () =>
      import('./ajustes-inventario/ajustes-inventario.component').then(
        (m) => m.AjustesInventarioComponent,
      ),
  },
];
