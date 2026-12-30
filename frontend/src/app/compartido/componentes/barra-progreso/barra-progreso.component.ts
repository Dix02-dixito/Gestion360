import { Component, ChangeDetectionStrategy, input, computed } from '@angular/core';

@Component({
  selector: 'g-barra-progreso',
  templateUrl: './barra-progreso.component.html',
  styleUrl: './barra-progreso.component.scss',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BarraProgresoComponent {
  readonly valor = input.required<number>();
  readonly etiqueta = input.required<string>();
  readonly tono = input<'normal' | 'aviso' | 'peligro'>('normal');
  readonly color = input<string>();
  readonly nivel = computed(() => Math.min(100, Math.max(0, this.valor() || 0)));
}
