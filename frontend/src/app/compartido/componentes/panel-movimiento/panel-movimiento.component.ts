import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MovimientoStockDto } from '@app/nucleo/api/model/movimientoStockDto';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { motivos, tiposMovimiento } from '@app/nucleo/utilidades/inventario';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { PanelLateralComponent } from '@app/compartido/componentes/panel-lateral/panel-lateral.component';
@Component({
  selector: 'g-panel-movimiento',
  imports: [PanelLateralComponent, ListaDetalleComponent, RouterLink],
  templateUrl: './panel-movimiento.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PanelMovimientoComponent {
  readonly capa = inyectarCapa<MovimientoStockDto, void>();
  readonly movimiento = this.capa.datos;
  readonly detalles = [
    {
      etiqueta: 'Fecha y hora',
      valor: new Date(this.movimiento.fecha).toLocaleString('es-PE', { timeZone: 'America/Lima' }),
    },
    { etiqueta: 'Tipo', valor: tiposMovimiento[this.movimiento.tipo] },
    { etiqueta: 'Cantidad', valor: this.movimiento.cantidad },
    { etiqueta: 'Stock resultante', valor: this.movimiento.stockResultante },
    { etiqueta: 'Costo unitario', valor: moneda(this.movimiento.costoUnitario) },
    { etiqueta: 'Documento de origen', valor: this.movimiento.referenciaId },
    { etiqueta: 'Motivo', valor: this.movimiento.motivo ? motivos[this.movimiento.motivo] : '—' },
    { etiqueta: 'Observación', valor: this.movimiento.observacion || '—' },
  ];
}
