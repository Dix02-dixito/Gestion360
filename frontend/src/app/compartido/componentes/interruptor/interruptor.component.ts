import { Component, ChangeDetectionStrategy, input, model, forwardRef } from '@angular/core';
import { ControlValor } from '../../modelos/control-valor';
import { NG_VALUE_ACCESSOR } from '@angular/forms';
@Component({
  selector: 'g-interruptor',
  templateUrl: './interruptor.component.html',
  styleUrl: './interruptor.component.scss',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => InterruptorComponent), multi: true },
  ],
})
export class InterruptorComponent extends ControlValor<boolean> {
  readonly valor = model(false);
  readonly etiqueta = input.required<string>();
  readonly deshabilitado = input(false);
}
