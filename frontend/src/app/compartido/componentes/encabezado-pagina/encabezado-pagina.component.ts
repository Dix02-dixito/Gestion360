import { Component, ChangeDetectionStrategy, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LucideDynamicIcon, LucideChevronRight } from '@lucide/angular';
@Component({
  selector: 'g-encabezado-pagina',
  templateUrl: './encabezado-pagina.component.html',
  styleUrl: './encabezado-pagina.component.scss',
  imports: [RouterLink, LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EncabezadoPaginaComponent {
  readonly titulo = input.required<string>();
  readonly subtitulo = input('');
  readonly migas = input<readonly { nombre: string; ruta: string }[]>([]);
  readonly flecha = LucideChevronRight;
}
