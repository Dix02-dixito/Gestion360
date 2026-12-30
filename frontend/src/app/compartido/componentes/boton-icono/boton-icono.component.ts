import { Component, ChangeDetectionStrategy, input } from '@angular/core';
import { LucideDynamicIcon, LucideIcon } from '@lucide/angular';
@Component({
  selector: 'g-boton-icono',
  templateUrl: './boton-icono.component.html',
  styleUrl: './boton-icono.component.scss',
  imports: [LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BotonIconoComponent {
  readonly icono = input.required<LucideIcon>();
  readonly etiqueta = input.required<string>();
  readonly deshabilitado = input(false);
  readonly peligro = input(false);
}
