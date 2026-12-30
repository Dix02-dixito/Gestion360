import { Component, ChangeDetectionStrategy, input, computed, output, model } from '@angular/core';
import { LucideChevronLeft, LucideChevronRight } from '@lucide/angular';
import { BotonIconoComponent } from '../boton-icono/boton-icono.component';
import { EventoCalendario, MesCalendario, mesActual, diasMes } from '../../modelos/calendario';
@Component({
  selector: 'g-calendario-mensual',
  templateUrl: './calendario-mensual.component.html',
  styleUrl: './calendario-mensual.component.scss',
  imports: [BotonIconoComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CalendarioMensualComponent {
  readonly mes = model<MesCalendario>(mesActual());
  readonly eventos = input<readonly EventoCalendario[]>([]);
  readonly elegir = output<string>();
  readonly seleccionado = input<string>();
  readonly anterior = LucideChevronLeft;
  readonly siguiente = LucideChevronRight;
  readonly semana = ['Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb', 'Dom'];
  readonly titulo = computed(() =>
    new Date(Date.UTC(this.mes().anio, this.mes().mes - 1, 1)).toLocaleDateString('es-PE', {
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC',
    }),
  );
  readonly dias = computed(() => diasMes(this.mes(), this.eventos()));
  cambiar(salto: number) {
    const fecha = new Date(Date.UTC(this.mes().anio, this.mes().mes - 1 + salto));
    this.mes.set({ anio: fecha.getUTCFullYear(), mes: fecha.getUTCMonth() + 1 });
  }
}
