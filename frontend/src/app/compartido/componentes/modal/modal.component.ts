import { Component, ChangeDetectionStrategy, input } from '@angular/core';
import { CdkTrapFocus } from '@angular/cdk/a11y';
import { LucideIcon, LucideDynamicIcon, LucideX } from '@lucide/angular';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { BotonIconoComponent } from '../boton-icono/boton-icono.component';
@Component({
  selector: 'g-modal',
  templateUrl: './modal.component.html',
  styleUrl: './modal.component.scss',
  imports: [CdkTrapFocus, LucideDynamicIcon, BotonIconoComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ModalComponent {
  readonly titulo = input.required<string>();
  readonly icono = input<LucideIcon>();
  readonly grande = input(false);
  readonly peligro = input(false);
  readonly capa = inyectarCapa<unknown, unknown>();
  readonly cerrar = LucideX;
}
