import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { EstadoVacioComponent } from '../estado-vacio/estado-vacio.component';
import { EsqueletoCargaComponent } from '../esqueleto-carga/esqueleto-carga.component';
import { BotonComponent } from '../boton/boton.component';

@Component({
  selector: 'g-estado-consulta',
  templateUrl: './estado-consulta.component.html',
  imports: [EstadoVacioComponent, EsqueletoCargaComponent, BotonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EstadoConsultaComponent {
  readonly fallo = input.required<boolean>();
  readonly reintentar = output<void>();
}
