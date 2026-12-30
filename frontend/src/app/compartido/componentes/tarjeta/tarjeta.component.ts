import { Component, ChangeDetectionStrategy, input } from '@angular/core';

@Component({
  selector: 'g-tarjeta',
  templateUrl: './tarjeta.component.html',
  styleUrl: './tarjeta.component.scss',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TarjetaComponent {
  readonly titulo = input('');
  readonly subtitulo = input('');
}
