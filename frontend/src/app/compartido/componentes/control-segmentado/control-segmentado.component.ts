import { Component, ChangeDetectionStrategy, input, model } from '@angular/core';
import { OpcionSelect } from '../../modelos/opcion-select';
@Component({
  selector: 'g-control-segmentado',
  templateUrl: './control-segmentado.component.html',
  styleUrl: './control-segmentado.component.scss',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ControlSegmentadoComponent<T extends string> {
  readonly etiqueta = input.required<string>();
  readonly opciones = input.required<readonly OpcionSelect<T>[]>();
  readonly valor = model.required<T>();
  readonly subrayado = input(false);
  mover(evento: KeyboardEvent) {
    const botones = Array.from(
      (evento.currentTarget as HTMLElement).querySelectorAll<HTMLButtonElement>('button:enabled'),
    );
    const i = botones.findIndex((b) => b === evento.target);
    if (i < 0) return;
    const ultimo = botones.length - 1;
    const indices: Record<string, number> = {
      ArrowLeft: i === 0 ? ultimo : i - 1,
      ArrowRight: i === ultimo ? 0 : i + 1,
      Home: 0,
      End: ultimo,
    };
    const boton = botones[indices[evento.key]];
    if (boton) {
      evento.preventDefault();
      boton.focus();
      boton.click();
    }
  }
}
