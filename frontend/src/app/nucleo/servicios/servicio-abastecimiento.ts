import { inject, Injectable } from '@angular/core';
import { MateriasPrimasService } from '../api/api/materiasPrimas.service';
import { RecetasService } from '../api/api/recetas.service';
import { ServicioInventario } from './servicio-inventario';
import { todasLasPaginas } from '../utilidades/consulta';
import { forkJoin, map } from 'rxjs';
import { convertirArticulos } from '../utilidades/abastecimiento';
@Injectable({ providedIn: 'root' })
export class ServicioAbastecimiento {
  readonly inventario = inject(ServicioInventario);
  readonly recetas = inject(RecetasService);
  readonly materias = inject(MateriasPrimasService);
  catalogo() {
    return forkJoin({
      productos: this.inventario.productos(true),
      materias: todasLasPaginas((page) =>
        this.materias.materiasPrimasListar({ estado: 'Activo', page, pageSize: 100 }),
      ),
    }).pipe(
      map(({ productos, materias }) => ({
        productos,
        materias,
        articulos: convertirArticulos(materias, productos),
      })),
    );
  }
  listaRecetas(soloActivas = true) {
    return todasLasPaginas((page) =>
      this.recetas.recetasListar({ estado: soloActivas ? 'Activo' : undefined, page, pageSize: 100 }),
    );
  }
}
