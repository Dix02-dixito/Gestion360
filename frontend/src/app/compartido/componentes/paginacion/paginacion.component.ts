import { Component, ChangeDetectionStrategy, input, output, computed } from '@angular/core';
import { LucideDynamicIcon, LucideChevronLeft, LucideChevronRight } from '@lucide/angular';
@Component({
  selector: 'g-paginacion',
  templateUrl: './paginacion.component.html',
  styleUrl: './paginacion.component.scss',
  imports: [LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PaginacionComponent {
  readonly pagina = input.required<number>();
  readonly tamano = input.required<number>();
  readonly total = input.required<number>();
  readonly cambiar = output<number>();
  readonly anterior = LucideChevronLeft;
  readonly siguiente = LucideChevronRight;
  readonly paginas = computed(() => Math.ceil(this.total() / this.tamano()));
  readonly desde = computed(() => (this.total() ? (this.pagina() - 1) * this.tamano() + 1 : 0));
  readonly hasta = computed(() => Math.min(this.pagina() * this.tamano(), this.total()));
  readonly numeros = computed(() => {
    const cantidad = Math.min(5, this.paginas());
    const primero = Math.max(1, Math.min(this.pagina() - 2, this.paginas() - cantidad + 1));
    return Array.from({ length: cantidad }, (_, i) => primero + i);
  });
  ir(pagina: number) {
    if (pagina > 0 && pagina <= this.paginas() && pagina !== this.pagina()) this.cambiar.emit(pagina);
  }
}
