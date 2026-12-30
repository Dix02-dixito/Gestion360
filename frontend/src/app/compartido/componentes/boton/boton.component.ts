import { Component, ChangeDetectionStrategy, input } from '@angular/core';
import { LucideDynamicIcon, LucideIcon } from '@lucide/angular';
@Component({
  selector: 'g-boton',
  templateUrl: './boton.component.html',
  styleUrl: './boton.component.scss',
  imports: [LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class.bloque]': 'bloque()' },
})
export class BotonComponent {
  readonly variante = input<'primario' | 'secundario' | 'peligro' | 'fantasma'>('primario');
  readonly tamano = input<'normal' | 'sm'>('normal');
  readonly icono = input<LucideIcon>();
  readonly focoInicial = input(false);
  readonly bloque = input(false);
  readonly cargando = input(false);
  readonly deshabilitado = input(false);
  readonly tipo = input<'button' | 'submit' | 'reset'>('button');
  readonly formulario = input<string>();
  readonly textoCarga = input('Guardando…');
}
