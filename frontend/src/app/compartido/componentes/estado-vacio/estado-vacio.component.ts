import { Component, ChangeDetectionStrategy, input, output } from '@angular/core';
import { LucideDynamicIcon, LucideInbox, LucideIcon } from '@lucide/angular';
import { BotonComponent } from '../boton/boton.component';
@Component({
  selector: 'g-estado-vacio',
  templateUrl: './estado-vacio.component.html',
  styleUrl: './estado-vacio.component.scss',
  imports: [LucideDynamicIcon, BotonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EstadoVacioComponent {
  readonly icono = input<LucideIcon>(LucideInbox);
  readonly titulo = input('Sin resultados');
  readonly texto = input('No hay registros para mostrar.');
  readonly filtrado = input(false);
  readonly limpiar = output<void>();
}
