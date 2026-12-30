import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'g-marca',
  templateUrl: './marca.component.html',
  styleUrl: './marca.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MarcaComponent {
  readonly compacta = input(false);
}
