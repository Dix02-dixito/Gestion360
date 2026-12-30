import { Routes } from '@angular/router';
export const rutasProduccion: Routes = [
  {
    path: 'negocio/materias-primas',
    title: 'Materias primas · Gestión360',
    loadComponent: () =>
      import('./materias-primas/materias-primas.component').then((m) => m.MateriasPrimasComponent),
  },
  {
    path: 'negocio/recetas',
    title: 'Recetas y costos · Gestión360',
    loadComponent: () =>
      import('./recetas-costos/recetas-costos.component').then((m) => m.RecetasCostosComponent),
  },
  {
    path: 'negocio/lotes',
    title: 'Lotes de producción · Gestión360',
    loadComponent: () =>
      import('./lotes-produccion/lotes-produccion.component').then((m) => m.LotesProduccionComponent),
  },
  {
    path: 'negocio/lotes/nuevo',
    title: 'Registrar producción · Gestión360',
    loadComponent: () =>
      import('./registro-produccion/registro-produccion.component').then(
        (m) => m.RegistroProduccionComponent,
      ),
  },
];
