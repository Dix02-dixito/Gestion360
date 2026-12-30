import { Component, ChangeDetectionStrategy, input, model } from '@angular/core';
import { OpcionSelect } from '../../modelos/opcion-select';
import { ControlSegmentadoComponent } from '../control-segmentado/control-segmentado.component';
@Component({
  selector: 'g-pestanas',
  templateUrl: './pestanas.component.html',
  imports: [ControlSegmentadoComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'pestanas' },
})
export class PestanasComponent<T extends string> {
  readonly etiqueta = input.required<string>();
  readonly opciones = input.required<readonly OpcionSelect<T>[]>();
  readonly valor = model.required<T>();
}
