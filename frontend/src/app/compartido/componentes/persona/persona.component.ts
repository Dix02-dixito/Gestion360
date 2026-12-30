import { Component, ChangeDetectionStrategy, computed, input } from '@angular/core';
import { iniciales } from '@app/nucleo/utilidades/formatos';

@Component({
  selector: 'g-persona',
  imports: [],
  templateUrl: './persona.component.html',
  styleUrl: './persona.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PersonaComponent {
  readonly nombre = input.required<string>();
  readonly detalle = input<string | null>();
  readonly letras = computed(() => iniciales(this.nombre()));
}
