import { BarraProgresoComponent } from '@app/compartido/componentes/barra-progreso/barra-progreso.component';
import { PaginaMantenimientoComponent } from '@app/compartido/componentes/pagina-mantenimiento/pagina-mantenimiento.component';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  viewChild,
  TemplateRef,
} from '@angular/core';
import { CategoriaFinancieraDto } from '@app/nucleo/api/model/categoriaFinancieraDto';
import { DatosCategoriaFinanciera } from '@app/nucleo/api/model/datosCategoriaFinanciera';
import { TipoMovimiento } from '@app/nucleo/api/model/tipoMovimiento';
import { CategoriasFinancierasService } from '@app/nucleo/api/api/categoriasFinancieras.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { Celda } from '@app/compartido/modelos/columna-tabla';
import { Mantenimiento } from '@app/compartido/modelos/mantenimiento';
import { filtroEstado } from '@app/nucleo/utilidades/inventario';
import { valorEnum, estadoEditable, campoEstado } from '@app/nucleo/utilidades/abastecimiento';
import { moneda, porcentaje } from '@app/nucleo/utilidades/formatos';

import { tipos, filtroTipo, consultaCategorias } from '@app/nucleo/utilidades/finanzas';

@Component({
  selector: 'g-categorias-financieras',
  imports: [BarraProgresoComponent, PaginaMantenimientoComponent],
  templateUrl: './categorias-financieras.component.html',
  styleUrl: './categorias-financieras.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CategoriasFinancierasComponent {
  private readonly api = inject(CategoriasFinancierasService);
  private readonly informes = inject(ExportacionesService);
  private readonly participacion =
    viewChild<TemplateRef<Celda<CategoriaFinancieraDto>>>('participacion');
  readonly formatear = porcentaje;
  readonly config = computed<Mantenimiento<CategoriaFinancieraDto>>(() => ({
    clave: 'categorias-financieras',
    titulo: 'Categorías financieras',
    subtitulo: 'Participación de cada categoría en los ingresos o egresos del mes actual.',
    singular: 'categoría',
    nuevo: 'Nueva categoría',
    editar: 'Editar categoría',
    buscar: 'Buscar categoría…',
    tamano: 8,
    nombre: (c) => c.nombre,
    filtros: [filtroTipo, filtroEstado],
    columnas: [
      { clave: 'nombre', titulo: 'Categoría', ordenable: true },
      { clave: 'tipo', titulo: 'Tipo', ordenable: true },
      { clave: 'acumuladoMes', titulo: 'Acumulado del mes', tipo: 'moneda' },
      {
        clave: 'participacionPorcentaje',
        titulo: 'Participación',
        tipo: 'plantilla',
        plantilla: this.participacion(),
      },
      { clave: 'estado', titulo: 'Estado', tipo: 'estado', ordenable: true },
    ],
    campos: [
      { clave: 'nombre', etiqueta: 'Nombre', obligatorio: true, maximoCaracteres: 240 },
      {
        clave: 'tipo',
        etiqueta: 'Tipo',
        tipo: 'selector',
        obligatorio: true,
        opciones: tipos,
        ayuda: 'Una categoría con movimientos debe conservar su tipo.',
      },
      campoEstado,
    ],
    detalle: (c) => [
      { etiqueta: 'Tipo', valor: c.tipo },
      { etiqueta: 'Acumulado del mes', valor: moneda(c.acumuladoMes) },
      { etiqueta: 'Participación', valor: porcentaje(c.participacionPorcentaje) },
      { etiqueta: 'Estado', valor: c.estado },
    ],
    listar: (q) => this.api.categoriasFinancierasListar(consultaCategorias(q)),
    exportar: (q, formato) =>
      this.informes.exportacionesCategoriasFinancieras(
        { ...consultaCategorias(q, true), formato },
        'response',
      ),
    guardar: (v, original, context) => {
      const datosCategoriaFinanciera: DatosCategoriaFinanciera = {
        nombre: String(v['nombre']).trim(),
        tipo: valorEnum(TipoMovimiento, v['tipo']),
        estado: estadoEditable(v['estado']),
        rowVersion: original?.rowVersion,
      };
      return original
        ? this.api.categoriasFinancierasActualizar(
            { id: original.id, datosCategoriaFinanciera },
            'body',
            false,
            { context },
          )
        : this.api.categoriasFinancierasCrear({ datosCategoriaFinanciera }, 'body', false, { context });
    },
    archivar: (c) => this.api.categoriasFinancierasArchivar({ id: c.id }),
    restaurar: (c) => this.api.categoriasFinancierasRestaurar({ id: c.id }),
  }));
}
