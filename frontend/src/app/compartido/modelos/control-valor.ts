import { signal, ModelSignal } from '@angular/core';
import { ControlValueAccessor } from '@angular/forms';
export abstract class ControlValor<T> implements ControlValueAccessor {
  abstract readonly valor: ModelSignal<T>;
  readonly bloqueado = signal(false);
  private cambio: (valor: T) => void = () => undefined;
  tocar: () => void = () => undefined;
  registerOnTouched(fn: () => void) {
    this.tocar = fn;
  }
  registerOnChange(fn: (valor: T) => void) {
    this.cambio = fn;
  }
  writeValue(valor: T) {
    this.valor.set(valor);
  }
  setDisabledState(valor: boolean) {
    this.bloqueado.set(valor);
  }
  actualizar(valor: T) {
    if (this.bloqueado()) return;
    this.valor.set(valor);
    this.cambio(valor);
    this.tocar();
  }
}
