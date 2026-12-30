import { Component, ChangeDetectionStrategy, input } from '@angular/core';

@Component({
  selector: 'g-lista-detalle',
  templateUrl: './lista-detalle.component.html',
  styleUrl: './lista-detalle.component.scss',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListaDetalleComponent {
  readonly datos =
    input.required<readonly { etiqueta: string; valor: string | number | null | undefined }[]>();
}
