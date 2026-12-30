import { ChangeDetectionStrategy, Component, computed, inject, viewChild } from '@angular/core';
import { LucideCircleCheck, LucideEye } from '@lucide/angular';
import { forkJoin } from 'rxjs';
import { DetalleLoteComponent } from '../detalle-lote/detalle-lote.component';
import { TerminarLoteComponent } from '../terminar-lote/terminar-lote.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { ListadoOperacionesComponent } from '@app/compartido/componentes/listado-operaciones/listado-operaciones.component';
import { ColumnaTabla } from '@app/compartido/modelos/columna-tabla';
import { ExportarTabla } from '@app/compartido/modelos/exportacion';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';
import { FuenteTabla } from '@app/compartido/modelos/pagina-resultado';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { LotesService } from '@app/nucleo/api/api/lotes.service';
import { EstadoLote } from '@app/nucleo/api/model/estadoLote';
import { LoteResumenDto } from '@app/nucleo/api/model/loteResumenDto';
import { ServicioAbastecimiento } from '@app/nucleo/servicios/servicio-abastecimiento';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { ServicioPanelLateral } from '@app/nucleo/servicios/servicio-panel-lateral';
import { consultaLotes } from '@app/nucleo/utilidades/abastecimiento';
import { fechas, opciones } from '@app/nucleo/utilidades/comercio';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { porcentaje } from '@app/nucleo/utilidades/formatos';

@Component({
  selector: 'g-lotes-produccion',
  imports: [BotonIconoComponent, ListadoOperacionesComponent],
  templateUrl: './lotes-produccion.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LotesProduccionComponent {
  private readonly servicio = inject(ServicioAbastecimiento);
  private readonly api = inject(LotesService);
  private readonly informes = inject(ExportacionesService);
  private readonly panel = inject(ServicioPanelLateral);
  private readonly modal = inject(ServicioModal);
  readonly consulta = consultaReactiva(
    () => null,
    () =>
      forkJoin({
        recetas: this.servicio.listaRecetas(false),
        productos: this.servicio.inventario.productos(),
      }),
  );
  readonly filtros = computed<FiltroTabla[]>(() => [
    {
      clave: 'estado',
      titulo: 'Todos los estados',
      opciones: opciones(EstadoLote, (e) => (e === 'EnProceso' ? 'En proceso' : 'Terminado')),
    },
    {
      clave: 'recetaId',
      titulo: 'Todas las recetas',
      opciones: this.consulta.datos()?.recetas.map((r) => ({ valor: r.id, etiqueta: r.nombre })),
    },
    {
      clave: 'productoId',
      titulo: 'Todos los productos',
      opciones: this.consulta.datos()?.productos.map((p) => ({ valor: p.id, etiqueta: p.nombre })),
    },
    ...fechas,
  ]);
  readonly columnas: ColumnaTabla<LoteResumenDto>[] = [
    { clave: 'fecha', titulo: 'Fecha', tipo: 'fecha', ordenable: true },
    { clave: 'receta', titulo: 'Receta' },
    { clave: 'responsable', titulo: 'Responsable', ordenable: true },
    { clave: 'unidadesPlanificadas', titulo: 'Plan', alineacion: 'derecha', ordenable: true },
    {
      clave: 'unidadesObtenidas',
      titulo: 'Real',
      alineacion: 'derecha',
      ordenable: true,
      texto: (l) => (l.estado === 'Terminado' ? String(l.unidadesObtenidas) : '—'),
    },
    {
      clave: 'desperdicio',
      titulo: 'Falladas',
      alineacion: 'derecha',
      texto: (l) => (l.estado === 'Terminado' ? String(l.desperdicio) : '—'),
    },
    {
      clave: 'rendimientoPorcentaje',
      titulo: 'Rendimiento',
      tipo: 'porcentaje',
      texto: (l) => (l.estado === 'Terminado' ? porcentaje(l.rendimientoPorcentaje) : '—'),
    },
    { clave: 'costoTotal', titulo: 'Costo', tipo: 'moneda', ordenable: true },
    { clave: 'estado', titulo: 'Estado', tipo: 'estado', ordenable: true },
  ];
  readonly iconos = { ver: LucideEye, terminar: LucideCircleCheck };
  readonly fuente: FuenteTabla<LoteResumenDto> = (q) => this.api.lotesListar(consultaLotes(q));
  readonly exportar: ExportarTabla = (q, formato) =>
    this.informes.exportacionesLotes({ ...consultaLotes(q, true), formato }, 'response');
  private readonly lista = viewChild<ListadoOperacionesComponent<LoteResumenDto>>(
    ListadoOperacionesComponent,
  );
  async ver(l: LoteResumenDto) {
    await this.panel.abrir(DetalleLoteComponent, l.id);
    this.lista()?.recargar();
  }
  async terminar(l: LoteResumenDto) {
    await this.modal.abrir(TerminarLoteComponent, l);
    this.lista()?.recargar();
  }
}
