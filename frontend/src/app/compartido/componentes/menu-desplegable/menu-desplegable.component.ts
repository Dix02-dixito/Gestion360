import {
  Component,
  ChangeDetectionStrategy,
  input,
  output,
  computed,
  ElementRef,
  viewChild,
} from '@angular/core';
import { CdkConnectedOverlay, ConnectedPosition } from '@angular/cdk/overlay';
@Component({
  selector: 'g-menu-desplegable',
  templateUrl: './menu-desplegable.component.html',
  styleUrl: './menu-desplegable.component.scss',
  imports: [CdkConnectedOverlay],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MenuDesplegableComponent {
  readonly origen = input<HTMLElement | null>(null);
  readonly abierto = input(false);
  readonly izquierda = input(false);
  readonly ancho = input(false);
  readonly autoenfocar = input(true);
  readonly cerrar = output<void>();
  private readonly opciones = viewChild<ElementRef<HTMLElement>>('opciones');
  readonly posiciones = computed<ConnectedPosition[]>(() => {
    const lado = this.izquierda() ? 'start' : 'end';
    return [
      { originX: lado, originY: 'bottom', overlayX: lado, overlayY: 'top', offsetY: 9 },
      { originX: lado, originY: 'top', overlayX: lado, overlayY: 'bottom', offsetY: -9 },
    ];
  });
  enfocarPrimera() {
    this.opciones()?.nativeElement.querySelector<HTMLElement>('a,button:enabled')?.focus();
  }
  adjuntar() {
    if (this.autoenfocar()) queueMicrotask(() => this.enfocarPrimera());
  }
  fuera(evento: MouseEvent) {
    if (!(evento.target instanceof Node && this.origen()?.contains(evento.target))) this.cerrar.emit();
  }
  teclado(evento: KeyboardEvent) {
    if (evento.key === 'Escape') {
      this.origen()?.focus();
      this.cerrar.emit();
      return;
    }
    const panel = this.opciones()?.nativeElement;
    if (
      !panel ||
      !panel.contains(document.activeElement) ||
      !['Tab', 'ArrowUp', 'ArrowDown'].includes(evento.key)
    )
      return;
    const elementos = Array.from(panel.querySelectorAll<HTMLElement>('a, button:enabled'));
    const indice = elementos.findIndex((elemento) => elemento === document.activeElement);
    const paso = evento.shiftKey || evento.key === 'ArrowUp' ? -1 : 1;
    const destino = indice + paso;
    if (evento.key === 'Tab') {
      if (destino < 0 || destino >= elementos.length) {
        this.origen()?.focus();
        this.cerrar.emit();
      }
      return;
    }
    evento.preventDefault();
    elementos[(destino + elementos.length) % elementos.length]?.focus();
  }
}
