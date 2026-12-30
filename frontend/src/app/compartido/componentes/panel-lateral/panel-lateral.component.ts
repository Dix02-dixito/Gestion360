import { Component, ChangeDetectionStrategy, input } from '@angular/core';
import { CdkTrapFocus } from '@angular/cdk/a11y';
import { LucideX } from '@lucide/angular';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { BotonIconoComponent } from '../boton-icono/boton-icono.component';
@Component({
  selector: 'g-panel-lateral',
  templateUrl: './panel-lateral.component.html',
  styleUrl: './panel-lateral.component.scss',
  imports: [CdkTrapFocus, BotonIconoComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PanelLateralComponent {
  readonly titulo = input.required<string>();
  readonly subtitulo = input('');
  readonly capa = inyectarCapa<unknown, unknown>();
  readonly cerrar = LucideX;
}
