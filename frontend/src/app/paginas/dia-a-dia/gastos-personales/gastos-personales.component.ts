import { PaginaMantenimientoComponent } from '@app/compartido/componentes/pagina-mantenimiento/pagina-mantenimiento.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { GastoPersonalDto } from '@app/nucleo/api/model/gastoPersonalDto';
import { GastosPersonalesService } from '@app/nucleo/api/api/gastosPersonales.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { Mantenimiento } from '@app/compartido/modelos/mantenimiento';

import {
  preparacion,
  consultaPersonal,
  datosPersonales,
  fechaLocal,
  catalogosPersonales,
} from '@app/nucleo/utilidades/personal';

@Component({
  selector: 'g-gastos-personales',
  imports: [PaginaMantenimientoComponent, EstadoConsultaComponent],
  templateUrl: './gastos-personales.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GastosPersonalesComponent {
  private readonly api = inject(GastosPersonalesService);
  private readonly informes = inject(ExportacionesService);
  readonly consulta = catalogosPersonales('Gasto');
  readonly config = computed<Mantenimiento<GastoPersonalDto> | null>(() => {
    const datos = this.consulta.datos();
    if (!datos) return null;
    const base = preparacion('Gasto', datos.cuentas, datos.categorias);
    return {
      clave: 'personal-gastos',
      titulo: 'Gastos personales',
      singular: 'gasto',
      nuevo: 'Nuevo gasto',
      editar: 'Editar gasto',
      subtitulo: 'Controla tus pagos fijos y variables por categoría y cuenta.',
      tamano: 8,
      buscar: 'Buscar gasto…',
      nombre: (f) => f.descripcion,
      campos: base.campos,
      filtros: base.filtros,
      columnas: [{ clave: 'descripcion', titulo: 'Gasto', ordenable: true }, ...base.columnas],
      valores: (x) => ({ ...x, fecha: fechaLocal(x.fecha) }),
      listar: (q) => this.api.gastosPersonalesListar(consultaPersonal(q)),
      exportar: (q, formato) =>
        this.informes.exportacionesGastosPersonales(
          { ...consultaPersonal(q, true), formato },
          'response',
        ),
      guardar: (v, x, context) => {
        const datosGasto = {
          ...datosPersonales(v, x),
          descripcion: String(v['descripcion']).trim(),
          diaPago: Number(v['diaPago']) || null,
          categoriaId: String(v['categoriaId'] ?? ''),
        };
        return x
          ? this.api.gastosPersonalesActualizar({ id: x.id, datosGasto }, 'body', false, { context })
          : this.api.gastosPersonalesCrear({ datosGasto }, 'body', false, { context });
      },
      archivar: (x) => this.api.gastosPersonalesArchivar({ id: x.id }),
      restaurar: (x) => this.api.gastosPersonalesRestaurar({ id: x.id }),
    };
  });
}
