import { Component, ChangeDetectionStrategy, input } from '@angular/core';
import { LucideDynamicIcon, LucideIcon } from '@lucide/angular';
@Component({
  selector: 'g-elemento-lista',
  templateUrl: './elemento-lista.component.html',
  styleUrl: './elemento-lista.component.scss',
  imports: [LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ElementoListaComponent {
  readonly titulo = input.required<string>();
  readonly subtitulo = input('');
  readonly icono = input<LucideIcon>();
  readonly valor = input('');
}
