import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { map } from 'rxjs';
import { TerminarLoteComponent } from '../terminar-lote/terminar-lote.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { InsigniaEstadoComponent } from '@app/compartido/componentes/insignia-estado/insignia-estado.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { PanelLateralComponent } from '@app/compartido/componentes/panel-lateral/panel-lateral.component';
import { TablaInsumosComponent } from '@app/compartido/componentes/tabla-insumos/tabla-insumos.component';
import { LotesService } from '@app/nucleo/api/api/lotes.service';
import { LoteDto } from '@app/nucleo/api/model/loteDto';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { fechaHora } from '@app/nucleo/utilidades/comercio';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { fechaCorta, moneda, porcentaje } from '@app/nucleo/utilidades/formatos';

@Component({
  selector: 'g-detalle-lote',
  imports: [
    PanelLateralComponent,
    InsigniaEstadoComponent,
    ListaDetalleComponent,
    TablaInsumosComponent,
    EstadoConsultaComponent,
    BotonComponent,
  ],
  templateUrl: './detalle-lote.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DetalleLoteComponent {
  readonly capa = inyectarCapa<string, void>();
  private readonly api = inject(LotesService);
  private readonly modal = inject(ServicioModal);
  readonly consulta = consultaReactiva(
    () => this.capa.datos,
    (id) =>
      this.api.lotesObtener({ id }).pipe(
        map((l) => ({
          lote: l,
          datos: [
            { etiqueta: 'Producto', valor: l.producto },
            { etiqueta: 'Responsable', valor: l.responsable },
            { etiqueta: 'Inicio', valor: fechaCorta(l.fecha) },
            ...(l.terminadoEn ? [{ etiqueta: 'Cierre', valor: fechaHora(l.terminadoEn) }] : []),
            { etiqueta: 'N.º de lotes', valor: l.numeroLotes },
            { etiqueta: 'Unidades planificadas', valor: l.unidadesPlanificadas },
            ...(l.estado === 'Terminado'
              ? [
                  { etiqueta: 'Unidades obtenidas', valor: l.unidadesObtenidas },
                  { etiqueta: 'Unidades falladas', valor: l.desperdicio },
                  { etiqueta: 'Rendimiento', valor: porcentaje(l.rendimientoPorcentaje) },
                ]
              : []),
            ...(l.motivo ? [{ etiqueta: 'Motivo', valor: l.motivo }] : []),
          ],
          costos: [
            { etiqueta: 'Materiales', valor: moneda(l.costoMateriales ?? 0) },
            { etiqueta: 'Mano de obra', valor: moneda(l.manoObra ?? 0) },
            { etiqueta: 'Costos indirectos', valor: moneda(l.costosIndirectos ?? 0) },
            { etiqueta: 'Costo total', valor: moneda(l.costoTotal) },
            ...(l.costoUnitarioReal != null
              ? [{ etiqueta: 'Costo unitario real', valor: moneda(l.costoUnitarioReal) }]
              : []),
          ],
        })),
      ),
  );
  async terminar(l: LoteDto) {
    await this.modal.abrir(TerminarLoteComponent, l);
    this.consulta.recargar();
  }
}
