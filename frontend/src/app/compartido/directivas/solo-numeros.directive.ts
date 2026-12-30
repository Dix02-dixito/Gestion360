import { Directive, ElementRef, inject } from '@angular/core';
@Directive({ selector: 'input[gSoloNumeros]', host: { inputmode: 'numeric', '(input)': 'limpiar()' } })
export class SoloNumerosDirective {
  private readonly campo = inject<ElementRef<HTMLInputElement>>(ElementRef);
  limpiar() {
    const input = this.campo.nativeElement;
    const limpio = input.value.replace(/\D/g, '');
    if (input.value === limpio) return;
    const posicion = input.value
      .slice(0, input.selectionStart ?? input.value.length)
      .replace(/\D/g, '').length;
    input.value = limpio;
    if (input.selectionStart !== null) input.setSelectionRange(posicion, posicion);
    input.dispatchEvent(new Event('input', { bubbles: true }));
  }
}
