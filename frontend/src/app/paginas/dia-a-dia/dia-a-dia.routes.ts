import { Routes } from '@angular/router';
export const rutasPersonales: Routes = [
  {
    path: 'personal/panel',
    title: 'Mi día a día · Gestión360',
    loadComponent: () =>
      import('./panel-personal/panel-personal.component').then((m) => m.PanelPersonalComponent),
  },
  {
    path: 'personal/ingresos',
    title: 'Ingresos personales · Gestión360',
    loadComponent: () =>
      import('./ingresos-personales/ingresos-personales.component').then(
        (m) => m.IngresosPersonalesComponent,
      ),
  },
  {
    path: 'personal/gastos',
    title: 'Gastos personales · Gestión360',
    loadComponent: () =>
      import('./gastos-personales/gastos-personales.component').then((m) => m.GastosPersonalesComponent),
  },
  {
    path: 'personal/categorias',
    title: 'Categorías personales · Gestión360',
    loadComponent: () =>
      import('./categorias-personales/categorias-personales.component').then(
        (m) => m.CategoriasPersonalesComponent,
      ),
  },
  {
    path: 'personal/calendario',
    title: 'Calendario de pagos · Gestión360',
    loadComponent: () =>
      import('./calendario-pagos/calendario-pagos.component').then((m) => m.CalendarioPagosComponent),
  },
  {
    path: 'personal/gastos-hormiga',
    title: 'Gastos hormiga · Gestión360',
    loadComponent: () =>
      import('./gastos-hormiga/gastos-hormiga.component').then((m) => m.GastosHormigaComponent),
  },
  {
    path: 'personal/presupuestos',
    title: 'Presupuestos · Gestión360',
    loadComponent: () =>
      import('./presupuestos/presupuestos.component').then((m) => m.PresupuestosComponent),
  },
  {
    path: 'personal/simulador',
    title: 'Simulador de ahorro · Gestión360',
    loadComponent: () =>
      import('./simulador-ahorro/simulador-ahorro.component').then((m) => m.SimuladorAhorroComponent),
  },
  {
    path: 'personal/reportes',
    title: 'Reportes personales · Gestión360',
    loadComponent: () =>
      import('./reportes-personales/reportes-personales.component').then(
        (m) => m.ReportesPersonalesComponent,
      ),
  },
];
