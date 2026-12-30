import { PanelLateralComponent } from '@app/compartido/componentes/panel-lateral/panel-lateral.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { Component, ChangeDetectionStrategy, computed, inject } from '@angular/core';
import { TransferenciasService } from '@app/nucleo/api/api/transferencias.service';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { nombreEspacio, tiposTransferencia } from '@app/nucleo/utilidades/cuentas';
import { fechaCorta, moneda } from '@app/nucleo/utilidades/formatos';

@Component({
  selector: 'g-detalle-transferencia',
  imports: [PanelLateralComponent, ListaDetalleComponent, EstadoConsultaComponent, BotonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './detalle-transferencia.component.html',
})
export class DetalleTransferenciaComponent {
  readonly capa = inyectarCapa<string, void>();
  private readonly api = inject(TransferenciasService);
  readonly consulta = consultaReactiva(
    () => this.capa.datos,
    (id) => this.api.transferenciasObtener({ id }),
  );
  readonly datos = computed(() => {
    const t = this.consulta.datos();
    return t
      ? [
          { etiqueta: 'Fecha', valor: fechaCorta(t.fecha) },
          { etiqueta: 'Tipo', valor: tiposTransferencia[t.tipo] },
          { etiqueta: 'Origen', valor: t.cuentaOrigen + ' · ' + nombreEspacio(t.espacioOrigen) },
          { etiqueta: 'Destino', valor: t.cuentaDestino + ' · ' + nombreEspacio(t.espacioDestino) },
          { etiqueta: 'Concepto', valor: t.concepto },
          { etiqueta: 'Monto', valor: moneda(t.monto) },
          {
            etiqueta: 'Estado',
            valor: t.anuladaEn ? 'Anulada el ' + fechaCorta(t.anuladaEn) : 'Completada',
          },
        ]
      : [];
  });
}
