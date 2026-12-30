import { PanelLateralComponent } from '@app/compartido/componentes/panel-lateral/panel-lateral.component';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { EventoPersonalDto } from '@app/nucleo/api/model/eventoPersonalDto';
import { moneda, fechaCorta } from '@app/nucleo/utilidades/formatos';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';

@Component({
  selector: 'g-detalle-dia',
  imports: [PanelLateralComponent, ElementoListaComponent, BotonComponent],
  templateUrl: './detalle-dia.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DetalleDiaComponent {
  readonly capa = inyectarCapa<{ dia: string; eventos: EventoPersonalDto[] }, boolean>();
  readonly titulo = fechaCorta(this.capa.datos.dia + 'T12:00:00Z');
  readonly dinero = moneda;
}
