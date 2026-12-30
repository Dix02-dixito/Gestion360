import { Component, ChangeDetectionStrategy, input, model, forwardRef } from '@angular/core';
import { ControlValor } from '../../modelos/control-valor';
import { NG_VALUE_ACCESSOR } from '@angular/forms';
import { LucideDynamicIcon, LucidePlus, LucideMinus } from '@lucide/angular';
@Component({
  selector: 'g-selector-cantidad',
  templateUrl: './selector-cantidad.component.html',
  styleUrl: './selector-cantidad.component.scss',
  imports: [LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => SelectorCantidadComponent),
      multi: true,
    },
  ],
})
export class SelectorCantidadComponent extends ControlValor<number> {
  readonly valor = model(1);
  readonly minimo = input(1);
  readonly maximo = input(Number.MAX_SAFE_INTEGER);
  readonly etiqueta = input('Cantidad');
  readonly menos = LucideMinus;
  readonly mas = LucidePlus;
  cambiar(paso: number) {
    const valor = this.valor() + paso;
    if (valor >= this.minimo() && valor <= this.maximo()) this.actualizar(valor);
  }
}
