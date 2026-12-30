import { Component, ChangeDetectionStrategy, inject, effect } from '@angular/core';
import { RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { LucideDownload } from '@lucide/angular';
import { VentaDto } from '@app/nucleo/api/model/ventaDto';
import { ServicioComercio } from '@app/nucleo/servicios/servicio-comercio';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { Accion } from '@app/nucleo/utilidades/accion';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { deuda, fechaHora } from '@app/nucleo/utilidades/comercio';
import { PanelLateralComponent } from '@app/compartido/componentes/panel-lateral/panel-lateral.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { LineasDocumentoComponent } from '@app/compartido/componentes/lineas-documento/lineas-documento.component';
import { ResumenImportesComponent } from '@app/compartido/componentes/resumen-importes/resumen-importes.component';
import { PagosDocumentoComponent } from '@app/compartido/componentes/pagos-documento/pagos-documento.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { InsigniaEstadoComponent } from '@app/compartido/componentes/insignia-estado/insignia-estado.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
@Component({
  selector: 'g-panel-venta',
  imports: [
    RouterLink,
    PanelLateralComponent,
    ListaDetalleComponent,
    LineasDocumentoComponent,
    ResumenImportesComponent,
    PagosDocumentoComponent,
    BotonComponent,
    EstadoConsultaComponent,
    InsigniaEstadoComponent,
    AlertaComponent,
  ],
  templateUrl: './panel-venta.component.html',
  styleUrl: './panel-venta.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PanelVentaComponent {
  readonly capa = inyectarCapa<string, void>();
  private readonly servicio = inject(ServicioComercio);
  private readonly modal = inject(ServicioModal);
  readonly descarga = new Accion();
  readonly anulacion = new Accion();
  readonly icono = LucideDownload;
  readonly consulta = consultaReactiva(
    () => this.capa.datos,
    (id) =>
      this.servicio.ventas.ventasObtener({ id }).pipe(
        map((v) => ({
          venta: v,
          datos: [
            { etiqueta: 'Cliente', valor: v.cliente },
            { etiqueta: 'Fecha', valor: fechaHora(v.fecha) },
            { etiqueta: 'Método', valor: v.metodo },
            { etiqueta: 'Recibido', valor: moneda(v.montoRecibido) },
            { etiqueta: 'Vuelto', valor: moneda(v.vuelto) },
            ...(v.vencimiento && v.saldoPendiente
              ? [{ etiqueta: 'Vence', valor: fechaHora(v.vencimiento) }]
              : []),
          ],
        })),
      ),
  );
  constructor() {
    effect(() => this.capa.ocupada.set(this.anulacion.ocupada()));
  }
  descargar(v: VentaDto) {
    this.servicio.comprobante(this.descarga, v);
  }
  async cobrar(v: VentaDto) {
    if (await this.modal.cobrar(deuda(v))) this.consulta.recargar();
  }
  async anular(v: VentaDto) {
    if (
      this.anulacion.ocupada() ||
      !(await this.modal.confirmar({
        titulo: 'Anular venta',
        texto:
          'Se restituirá el stock y se revertirán los cobros de ' + v.numero + '. ¿Quieres continuar?',
        confirmar: 'Anular venta',
        peligro: true,
      }))
    )
      return;
    this.anulacion.ejecutar(
      this.servicio.ventas.ventasAnular({ id: v.id }),
      this.consulta.recargar,
      'Venta ' + v.numero + ' anulada.',
    );
  }
}
