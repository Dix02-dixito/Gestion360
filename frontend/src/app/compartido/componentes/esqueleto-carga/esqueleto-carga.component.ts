import { Component, ChangeDetectionStrategy, input } from '@angular/core';

@Component({
  selector: 'g-esqueleto-carga',
  templateUrl: './esqueleto-carga.component.html',
  styleUrl: './esqueleto-carga.component.scss',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EsqueletoCargaComponent {
  readonly tipo = input<'pagina' | 'tabla' | 'bloque'>('pagina');
}
