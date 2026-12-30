import { Component, ChangeDetectionStrategy, input } from '@angular/core';

@Component({
  selector: 'g-linea-tiempo',
  templateUrl: './linea-tiempo.component.html',
  styleUrl: './linea-tiempo.component.scss',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LineaTiempoComponent {
  readonly eventos =
    input.required<readonly { id: string; titulo: string; fecha: string; detalle?: string }[]>();
}
