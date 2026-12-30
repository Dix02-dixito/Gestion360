import { Component, ChangeDetectionStrategy, input, computed, inject } from '@angular/core';
import { BaseChartDirective, provideCharts, withDefaultRegisterables } from 'ng2-charts';
import { EstadoEspacio } from '@app/nucleo/estado/estado-espacio';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { ConfiguracionGrafico, construirGrafico } from '@app/nucleo/utilidades/graficos';
import { EstadoVacioComponent } from '../estado-vacio/estado-vacio.component';
@Component({
  selector: 'g-grafico',
  templateUrl: './grafico.component.html',
  imports: [BaseChartDirective, EstadoVacioComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [provideCharts(withDefaultRegisterables())],
})
export class GraficoComponent {
  readonly configuracion = input.required<ConfiguracionGrafico>();
  readonly etiqueta = input.required<string>();
  readonly tamano = input<'sm' | 'normal' | 'lg'>('normal');
  private readonly espacio = inject(EstadoEspacio);
  private readonly periodo = inject(EstadoPeriodo);
  readonly claves = computed(() => [
    this.espacio.actual() + '/' + this.periodo.seleccionado().id + '/' + this.configuracion().tipo,
  ]);
  readonly grafico = computed(() =>
    construirGrafico(
      this.configuracion(),
      this.espacio.actual(),
      matchMedia('(prefers-reduced-motion: reduce)').matches,
    ),
  );
  readonly hayDatos = computed(() => {
    const c = this.configuracion();
    return c.tipo === 'burbuja'
      ? c.puntos.length > 0
      : c.series.some(
          (s) => s.valores.length > 0 && (c.tipo !== 'dona' || s.valores.some((v) => v !== 0)),
        );
  });
  readonly alternativa = computed(() => {
    const c = this.configuracion();
    return c.tipo === 'burbuja'
      ? c.puntos.map((p) => p.nombre + ' ' + p.x + ', ' + p.y).join('. ')
      : c.etiquetas
          .map((e, i) => e + ' ' + c.series.map((s) => s.nombre + ' ' + s.valores[i]).join(', '))
          .join('. ');
  });
}
