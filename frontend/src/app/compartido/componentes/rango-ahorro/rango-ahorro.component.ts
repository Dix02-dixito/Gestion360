import { ChangeDetectionStrategy, Component, model, input } from '@angular/core';
@Component({
  selector: 'g-rango-ahorro',
  imports: [],
  templateUrl: './rango-ahorro.component.html',
  styleUrl: './rango-ahorro.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RangoAhorroComponent {
  readonly titulo = input.required<string>();
  readonly valor = model(0);
  readonly detalle = input('');
}
