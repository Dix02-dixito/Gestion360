import { ResultadoProduccion } from '@app/compartido/modelos/resultado-produccion';
import { porcentaje } from '@app/nucleo/utilidades/formatos';
import { Component, ChangeDetectionStrategy, input, computed } from '@angular/core';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';

@Component({
  selector: 'g-resultado-produccion',
  imports: [FormularioDinamicoComponent, ElementoListaComponent],
  templateUrl: './resultado-produccion.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ResultadoProduccionComponent {
  readonly resultado = input.required<ResultadoProduccion>();
  readonly planificadas = input.required<number>();
  readonly tasa = computed(() =>
    this.planificadas() ? porcentaje((this.resultado().obtenidas() / this.planificadas()) * 100) : '—',
  );
}
