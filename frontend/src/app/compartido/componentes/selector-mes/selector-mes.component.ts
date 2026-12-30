import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { ChangeDetectionStrategy, Component, model, computed } from '@angular/core';
import { LucideChevronLeft, LucideChevronRight } from '@lucide/angular';
import { MesCalendario } from '@app/compartido/modelos/calendario';
import { moverMes } from '@app/nucleo/utilidades/personal';

@Component({
  selector: 'g-selector-mes',
  imports: [BotonIconoComponent],
  templateUrl: './selector-mes.component.html',
  styleUrl: './selector-mes.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SelectorMesComponent {
  readonly mes = model.required<MesCalendario>();
  readonly anterior = LucideChevronLeft;
  readonly siguiente = LucideChevronRight;
  readonly titulo = computed(() =>
    new Date(Date.UTC(this.mes().anio, this.mes().mes - 1))
      .toLocaleDateString('es-PE', {
        month: 'long',
        year: 'numeric',
        timeZone: 'UTC',
      })
      .replace(' de ', ' '),
  );
  mover(salto: number) {
    this.mes.update((m) => moverMes(m, salto));
  }
}
