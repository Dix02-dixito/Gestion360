import { Directive, ElementRef, inject, afterNextRender } from '@angular/core';
@Directive({ selector: '[gAutofoco]' })
export class AutofocoDirective {
  private readonly elemento = inject<ElementRef<HTMLElement>>(ElementRef);
  constructor() {
    afterNextRender(() => this.elemento.nativeElement.focus());
  }
}
