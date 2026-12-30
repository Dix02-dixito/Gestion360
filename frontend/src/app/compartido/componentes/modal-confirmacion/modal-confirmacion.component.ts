import { Component, ChangeDetectionStrategy } from '@angular/core';
import { LucideCircleHelp, LucideTriangleAlert } from '@lucide/angular';
import { Confirmacion } from '../../modelos/confirmacion';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { ModalComponent } from '../modal/modal.component';
import { BotonComponent } from '../boton/boton.component';
@Component({
  selector: 'g-modal-confirmacion',
  templateUrl: './modal-confirmacion.component.html',
  styleUrl: './modal-confirmacion.component.scss',
  imports: [ModalComponent, BotonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ModalConfirmacionComponent {
  readonly capa = inyectarCapa<Confirmacion, boolean>();
  readonly datos = this.capa.datos;
  readonly icono = this.datos.icono ?? (this.datos.peligro ? LucideTriangleAlert : LucideCircleHelp);
}
