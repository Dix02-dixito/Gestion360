import { PaginaMantenimientoComponent } from '@app/compartido/componentes/pagina-mantenimiento/pagina-mantenimiento.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { IngresoPersonalDto } from '@app/nucleo/api/model/ingresoPersonalDto';
import { IngresosPersonalesService } from '@app/nucleo/api/api/ingresosPersonales.service';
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
  selector: 'g-ingresos-personales',
  imports: [PaginaMantenimientoComponent, EstadoConsultaComponent],
  templateUrl: './ingresos-personales.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IngresosPersonalesComponent {
  private readonly api = inject(IngresosPersonalesService);
  private readonly informes = inject(ExportacionesService);
  readonly consulta = catalogosPersonales('Ingreso');
  readonly config = computed<Mantenimiento<IngresoPersonalDto> | null>(() => {
    const datos = this.consulta.datos();
    if (!datos) return null;
    const base = preparacion('Ingreso', datos.cuentas, datos.categorias);
    return {
      clave: 'personal-ingresos',
      titulo: 'Ingresos personales',
      singular: 'ingreso',
      nuevo: 'Nuevo ingreso',
      editar: 'Editar ingreso',
      subtitulo: 'Consulta tus fuentes de ingreso y programa los próximos cobros.',
      tamano: 8,
      buscar: 'Buscar ingreso…',
      nombre: (f) => f.nombre,
      campos: base.campos,
      filtros: base.filtros,
      columnas: [{ clave: 'nombre', titulo: 'Ingreso', ordenable: true }, ...base.columnas],
      valores: (x) => ({ ...x, fecha: fechaLocal(x.fecha) }),
      listar: (q) => this.api.ingresosPersonalesListar(consultaPersonal(q)),
      exportar: (q, formato) =>
        this.informes.exportacionesIngresosPersonales(
          { ...consultaPersonal(q, true), formato },
          'response',
        ),
      guardar: (v, x, context) => {
        const datosIngreso = {
          ...datosPersonales(v, x),
          nombre: String(v['nombre']).trim(),
          diaCobro: Number(v['diaCobro']) || null,
          categoriaId: String(v['categoriaId'] ?? '') || null,
        };
        return x
          ? this.api.ingresosPersonalesActualizar({ id: x.id, datosIngreso }, 'body', false, { context })
          : this.api.ingresosPersonalesCrear({ datosIngreso }, 'body', false, { context });
      },
      archivar: (x) => this.api.ingresosPersonalesArchivar({ id: x.id }),
      restaurar: (x) => this.api.ingresosPersonalesRestaurar({ id: x.id }),
    };
  });
}
