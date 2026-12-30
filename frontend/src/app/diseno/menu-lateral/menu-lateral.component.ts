import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  LucideDynamicIcon,
  LucidePanelLeftClose,
  LucidePanelLeftOpen,
  LucideChevronRight,
  LucideStore,
  LucideWallet,
  LucideX,
} from '@lucide/angular';
import { MarcaComponent } from '@app/compartido/componentes/marca/marca.component';
import { EstadoEspacio } from '@app/nucleo/estado/estado-espacio';
import { actual, Entrada, menus } from '@app/nucleo/estado/navegacion';
@Component({
  selector: 'g-menu-lateral',
  templateUrl: './menu-lateral.component.html',
  styleUrl: './menu-lateral.component.scss',
  imports: [LucideDynamicIcon, RouterLink, MarcaComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class.plegado]': 'plegado()' },
})
export class MenuLateralComponent {
  private readonly router = inject(Router);
  private readonly eventos = toSignal(this.router.events);
  readonly espacio = inject(EstadoEspacio);
  readonly plegado = input(false);
  readonly alternar = output<void>();
  readonly cerrar = output<void>();
  readonly iconos = {
    plegar: LucidePanelLeftClose,
    abrir: LucidePanelLeftOpen,
    flecha: LucideChevronRight,
    negocio: LucideStore,
    personal: LucideWallet,
    cerrar: LucideX,
  };
  readonly grupos = computed(() => menus[this.espacio.actual()]);
  readonly activo = computed(() => {
    this.eventos();
    return actual(this.router.url)?.ruta;
  });
  readonly grupoActivo = computed(() => {
    const ruta = this.activo();
    return this.grupos()
      .flatMap((g) => g.entradas)
      .find((e) => e.hijos?.some((h) => h.ruta === ruta))?.nombre;
  });
  readonly abiertos = signal<string[]>([]);
  constructor() {
    effect(() => {
      const grupo = this.grupoActivo();
      this.abiertos.set(grupo ? [grupo] : []);
    });
  }
  desplegar(entrada: Entrada) {
    if (this.plegado()) {
      this.alternar.emit();
      this.abiertos.set([entrada.nombre]);
      return;
    }
    this.abiertos.update((grupos) =>
      grupos.includes(entrada.nombre)
        ? grupos.filter((n) => n !== entrada.nombre)
        : [...grupos, entrada.nombre],
    );
  }
}
